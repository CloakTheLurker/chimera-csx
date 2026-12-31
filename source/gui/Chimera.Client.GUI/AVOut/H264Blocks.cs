using System;
using System.Collections.Generic;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// Lossless H.264 at 16 times the size, for pixel games (upstream 443b6262, issue 890):
	/// H.264 describes a picture in blocks of 16 x 16 pixels, so with every pixel of the
	/// machine made one block, a block has a single colour and needs only one of three
	/// descriptions: the same as in the last frame, the same as the last frame's block
	/// some whole pixels away (scrolling), or a colour. The large picture is never made:
	/// frames are compared at the machine's size and written straight as H.264. The
	/// quantizers are chosen so that a decoder gets every block's colour back exactly, so
	/// the last frame as given is also the last frame as the decoder has it.
	///
	/// A colour is turned into 8-bit YUV (BT.709, limited range) once, as in any 4:2:0
	/// video; after that nothing is lost, and the halved colour resolution costs nothing
	/// since a block has one colour.
	///
	/// This is a port of upstream's h264_blocks.cpp; the names in brackets are the H.264
	/// standard's (ITU-T H.264), to look up. There is no pixel-shape (SAR) coming from
	/// this fork's encode path, so it stays square unless a caller passes one.
	/// </summary>
	public sealed class H264Blocks
	{
		/// <summary>a pixel's side in the video, and the largest picture taken: 256 wide
		/// is a video of 4096, what decoders in graphics cards commonly take, and H.264's
		/// level 6 has room for 544 rows of it</summary>
		public const int Side = 16, MaxWidth = 256, MaxHeight = 544;

		/// <summary>a frame that stands alone this often, for players to seek to</summary>
		public const int KeyEvery = 120;

		/// <summary>The H.264 level a picture of w x h at this frame rate needs: 60, 61 or
		/// 62 (6.0 to 6.2); 0 when it is too large or too fast for them all.</summary>
		public static int Level(int w, int h, long fpsNum, long fpsDen)
		{
			if (w < 1 || h < 1 || w > MaxWidth || h > MaxHeight || fpsNum < 1 || fpsDen < 1) return 0;
			// the blocks a second a decoder of each level keeps up with (MaxMBPS)
			var blocks = (double) w * h * fpsNum / fpsDen;
			return blocks <= 4177920 ? 60 : blocks <= 8355840 ? 61 : blocks <= 16711680 ? 62 : 0;
		}

		/// <summary>writes numbers of so many bits, highest bit first</summary>
		private sealed class Bits
		{
			private readonly List<byte> _out;
			private ulong _held;
			private int _n;

			public Bits(List<byte> output)
			{
				_out = output;
				_out.Clear();
			}

			public void Put(uint value, int count)
			{
				_held = (_held << count) | value;
				_n += count;
				while (_n >= 8)
				{
					_n -= 8;
					_out.Add((byte) (_held >> _n));
				}
			}

			/// <summary>a number of any size, small ones short: ue(v)</summary>
			public void Number(uint v)
			{
				var digits = 1;
				while (((v + 1) >> digits) != 0) digits++;
				Put(0, digits - 1);
				Put(v + 1, digits);
			}

			/// <summary>the same below zero too: se(v)</summary>
			public void SignedNumber(int v)
				=> Number(v > 0 ? (uint) (2 * v - 1) : (uint) (-2 * v));

			/// <summary>a 1, then zeros to a whole byte</summary>
			public void End()
			{
				Put(1, 1);
				if (_n > 0) Put(0, 8 - _n);
			}
		}

		private readonly struct Yuv
		{
			public readonly int Y, U, V;

			public Yuv(int y, int u, int v)
			{
				Y = y;
				U = u;
				V = v;
			}
		}

		/// <summary>BT.709, limited range, rounded to the nearest: brightness is 0.2126 r +
		/// 0.7152 g + 0.0722 b, here in ten thousandths, and u and v are what blue and red
		/// differ from it by, over 1.8556 and 1.5748. The 128 inside keeps what is divided
		/// above zero.</summary>
		private static Yuv YuvOf(uint p)
		{
			var r = (int) (p >> 16 & 255);
			var g = (int) (p >> 8 & 255);
			var b = (int) (p & 255);
			var light = 2126 * r + 7152 * g + 722 * b;
			const int forY = 255 * 10000, forU = 255 * 18556, forV = 255 * 15748;
			return new(
				16 + (219 * light + forY / 2) / forY,
				(128 * forU + 224 * (10000 * b - light) + forU / 2) / forU,
				(128 * forV + 224 * (10000 * r - light) + forV / 2) / forV);
		}

		/// <summary>A block's one number, its first (residual_block_cavlc with a single
		/// coefficient): `token` in 6 bits says there is one. A number is never 1 or -1
		/// here, as those are written another way: they come as twice or four times a
		/// difference.</summary>
		private static void OneNumber(Bits bits, int v, uint token)
		{
			var code = v > 0 ? (uint) (2 * v - 4) : (uint) (-2 * v - 3);
			bits.Put(token, 6);
			if (code < 14) bits.Put(1, (int) code + 1);
			else if (code < 30)
			{
				bits.Put(1, 15);
				bits.Put(code - 14, 4);
			}
			else
			{
				bits.Put(1, 16);
				bits.Put(code - 30, 12);
			}
			bits.Put(1, 1); // no zeros before it
		}

		private static int Middle(int a, int b, int c)
			=> Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c));

		private static long Gcd(long a, long b)
		{
			a = Math.Abs(a);
			b = Math.Abs(b);
			while (b != 0)
			{
				var t = a % b;
				a = b;
				b = t;
			}
			return a;
		}

		/// <summary>where a block's colour comes from in the last frame, in pixels; not
		/// `Known` for a block written as a colour, or outside the picture</summary>
		private struct Movement
		{
			public int X, Y;
			public bool Known;

			public Movement(int x, int y, bool known)
			{
				X = x;
				Y = y;
				Known = known;
			}
		}

		/// <summary>A frame's H.264, and whether it stands alone.</summary>
		public sealed class Frame
		{
			public byte[] Bytes = [ ];
			public bool Key;
		}

		private readonly int _width, _height;

		private int _sinceKey;

		private uint _keyId = 1;

		private uint[]? _last;

		/// <summary>the movements of the row above and of the row being written</summary>
		private Movement[] _above, _row;

		private readonly List<byte> _headers = [];
		private readonly List<byte> _content = [];

		private readonly Frame _frame = new();

		private readonly List<int> _changedRows = [];

		/// <summary>what a decoder is told once, before the first frame</summary>
		public byte[] Headers => _headers.ToArray();

		/// <summary>The picture's size, one that <see cref="Level"/> takes; the frame rate as a
		/// fraction; and the shape of a pixel (sarNum:sarDen, wide to high).</summary>
		public H264Blocks(int width, int height, long fpsNum, long fpsDen, long sarNum = 1, long sarDen = 1)
		{
			_width = width;
			_height = height;
			_above = new Movement[width];
			_row = new Movement[width];

			var rate = Math.Max(1, Gcd(fpsNum, fpsDen));
			fpsNum /= rate;
			fpsDen /= rate;
			if (sarNum < 1 || sarDen < 1) sarNum = sarDen = 1;
			var shape = Gcd(sarNum, sarDen);
			sarNum /= shape;
			sarDen /= shape;
			// 16 bits a side is what the header has room for
			while (sarNum > 65535 || sarDen > 65535)
			{
				sarNum = Math.Max(1, sarNum / 2);
				sarDen = Math.Max(1, sarDen / 2);
			}
			{
				// the sequence (seq_parameter_set)
				var b = new Bits(_content);
				b.Put(66, 8);   // Baseline, and within what every
				b.Put(0xC0, 8); // decoder of it has (Constrained Baseline)
				b.Put((uint) Level(width, height, fpsNum, fpsDen), 8);
				b.Number(0);
				b.Number(12); // frames are counted in 16 bits
				b.Number(2);  // frames are shown in the order they come
				b.Number(1);  // one earlier frame is looked at
				b.Put(0, 1);
				b.Number((uint) width - 1);
				b.Number((uint) height - 1);
				b.Put(1, 1); // whole frames, no fields
				b.Put(1, 1);
				b.Put(0, 1); // nothing cut off
				b.Put(1, 1); // how to show it follows (vui_parameters)
				b.Put(1, 1);
				if (sarNum == sarDen) b.Put(1, 8); // square pixels
				else
				{
					b.Put(255, 8); // a pixel's shape as two numbers
					b.Put((uint) sarNum, 16);
					b.Put((uint) sarDen, 16);
				}
				b.Put(0, 1);
				b.Put(1, 1);
				b.Put(5, 3);
				b.Put(0, 1); // limited range
				b.Put(1, 1);
				for (var i = 0; i < 3; i++) b.Put(1, 8); // BT.709: primaries, transfer, matrix
				b.Put(0, 1);
				// the exact frame rate, when it fits; the file's own times say it too
				var timed = fpsNum > 0 && fpsDen > 0 && fpsNum <= int.MaxValue && fpsDen <= int.MaxValue;
				b.Put(timed ? 1u : 0u, 1);
				if (timed)
				{
					b.Put((uint) fpsDen, 32);
					b.Put((uint) (2 * fpsNum), 32); // counted in half frames
					b.Put(1, 1);
				}
				b.Put(0, 4);
				b.End();
				Wrap(0x67, _headers);
			}
			{
				// the pictures (pic_parameter_set)
				var b = new Bits(_content);
				b.Number(0);
				b.Number(0);
				b.Put(0, 2);
				for (var i = 0; i < 3; i++) b.Number(0);
				b.Put(0, 3);
				b.SignedNumber(-4); // brightness at quantizer 22: twice a difference comes back as the difference
				b.SignedNumber(0);
				b.SignedNumber(-12); // colour at 10: four times a difference does
				b.Put(1, 1);          // a frame says that its edges are not smoothed
				b.Put(0, 2);
				b.End();
				Wrap(0x68, _headers);
			}
		}

		/// <summary>what is in _content, as a unit of its own (nal_unit) at the end of out.
		/// Two zero bytes and one of 3 or less would read as the start of a unit: a 3 goes
		/// between them</summary>
		private void Wrap(byte header, List<byte> output)
		{
			output.Add(0);
			output.Add(0);
			output.Add(0);
			output.Add(1);
			output.Add(header);
			var zeros = 0;
			foreach (var value in _content)
			{
				if (zeros >= 2 && value <= 3)
				{
					output.Add(3);
					zeros = 0;
				}
				output.Add(value);
				zeros = value == 0 ? zeros + 1 : 0;
			}
		}

		/// <summary>The next frame, from its pixels, width * height of them as 0xAARRGGBB,
		/// all alpha alike; good until the next call.</summary>
		public Frame Encode(ReadOnlySpan<uint> pixels)
		{
			if (pixels.Length != _width * _height) throw new ArgumentException($"expected {_width * _height} pixels, got {pixels.Length}", nameof(pixels));
			var key = _frame.Key = _last is null || _sinceKey == KeyEvery;
			if (key)
			{
				_sinceKey = 0;
				_keyId ^= 1;
			}
			var bits = new Bits(_content);
			bits.Number(0);
			bits.Number(key ? 7u : 5u); // colours only, or the last frame's blocks too
			bits.Number(0);
			bits.Put((uint) _sinceKey, 16);
			if (key) bits.Number(_keyId); // two key frames in a row differ in it
			bits.Put(0, key ? 2 : 3);
			bits.SignedNumber(0);
			bits.Number(1); // edges are not smoothed
			if (key) KeyBlocks(bits, pixels);
			else ChangedBlocks(bits, pixels);
			bits.End();
			_sinceKey++;
			_last = pixels.ToArray();
			var bytes = new List<byte>();
			Wrap(key ? (byte) 0x65 : (byte) 0x41, bytes);
			_frame.Bytes = bytes.ToArray();
			return _frame;
		}

		private void KeyBlocks(Bits bits, ReadOnlySpan<uint> now)
		{
			for (var y = 0; y < _height; y++)
			{
				for (var x = 0; x < _width; x++) Colour(bits, now, x, y, 0);
			}
		}

		/// <summary>a block of one colour, as what it differs by from the block to its left,
		/// or from the one above in the first column, or from grey (Intra_16x16)</summary>
		private void Colour(Bits bits, ReadOnlySpan<uint> now, int x, int y, uint firstType)
		{
			var at = (y * _width) + x;
			var from = new Yuv(128, 128, 128);
			uint brightnessFrom = 2, colourFrom = 0;
			if (x > 0)
			{
				from = YuvOf(now[at - 1]);
				brightnessFrom = colourFrom = 1;
			}
			else if (y > 0)
			{
				from = YuvOf(now[at - _width]);
				brightnessFrom = 0;
				colourFrom = 2;
			}
			var isYuv = YuvOf(now[at]);
			var dy = isYuv.Y - from.Y;
			var du = isYuv.U - from.U;
			var dv = isYuv.V - from.V;
			var coloured = du != 0 || dv != 0;
			bits.Number(firstType + 1 + brightnessFrom + (coloured ? 4u : 0u));
			bits.Number(colourFrom);
			bits.SignedNumber(0);
			if (dy == 0) bits.Put(1, 1);
			else OneNumber(bits, 2 * dy, 5);
			if (!coloured) return;
			foreach (var d in new[] { du, dv })
			{
				if (d == 0) bits.Put(1, 2);
				else OneNumber(bits, 4 * d, 7);
			}
		}

		/// <summary>how far the picture seems to have moved sideways, and how far up or down:
		/// of up to 16 pixels each way, the one that most pixels of a few changed rows agree
		/// with. Only the video's size depends on it, never the picture</summary>
		private void FindScroll(ReadOnlySpan<uint> now, uint[] last, List<int> changedRows, Movement[] found)
		{
			var rows = Math.Min(8, changedRows.Count);
			var most = new long[] { -1, -1 };
			for (var d = -16; d <= 16; d++)
			{
				if (d == 0) continue;
				var agree = new long[2];
				for (var i = 0; i < rows; i++)
				{
					var y = changedRows[i * changedRows.Count / rows];
					var isRow = now.Slice(y * _width, _width);
					var wasRow = last.AsSpan(y * _width, _width);
					for (var x = Math.Max(0, -d); x < Math.Min(_width, _width - d); x++)
					{
						if (isRow[x] == wasRow[x + d]) agree[0]++;
					}
					if (y + d < 0 || y + d >= _height) continue;
					wasRow = last.AsSpan((y + d) * _width, _width);
					for (var x = 0; x < _width; x++)
					{
						if (isRow[x] == wasRow[x]) agree[1]++;
					}
				}
				for (var k = 0; k < 2; k++)
				{
					if (agree[k] > most[k])
					{
						most[k] = agree[k];
						found[k] = k == 0 ? new Movement(d, 0, true) : new Movement(0, d, true);
					}
				}
			}
		}

		private void ChangedBlocks(Bits bits, ReadOnlySpan<uint> now)
		{
			var last = _last!;
			_changedRows.Clear();
			for (var y = 0; y < _height; y++)
			{
				if (!now.Slice(y * _width, _width).SequenceEqual(last.AsSpan(y * _width, _width)))
					_changedRows.Add(y);
			}
			var still = new Movement(0, 0, true);
			var scroll = new Movement[2];
			var scrollFound = false;
			uint unchanged = 0; // blocks passed over since the last one written (mb_skip_run)
			var next = 0;
			for (var y = 0; y < _height; y++)
			{
				if (next == _changedRows.Count || _changedRows[next] != y)
				{
					unchanged += (uint) _width;
					for (var x = 0; x < _width; x++) _above[x] = still;
					continue;
				}
				next++;
				for (var x = 0; x < _width; x++)
				{
					var at = (y * _width) + x;
					var isPixel = now[at];
					bool Fits(Movement m)
						=> m.X >= -128 && m.X < 128 && m.Y >= -32 && m.Y < 32
							&& x + m.X >= 0 && x + m.X < _width && y + m.Y >= 0 && y + m.Y < _height
							&& last[at + (m.Y * _width) + m.X] == isPixel;
					// the movement a decoder expects, from the blocks to the left,
					// above and above to the right (8.4.1.3)
					var left = x > 0 ? _row[x - 1] : default;
					var up = y > 0 ? _above[x] : default;
					var corner = y == 0 ? default : x + 1 < _width ? _above[x + 1] : x > 0 ? _above[x - 1] : default;
					var expected = still;
					if (y == 0)
					{
						if (left.Known) expected = left;
					}
					else if (((left.Known ? 1 : 0) + (up.Known ? 1 : 0) + (corner.Known ? 1 : 0)) == 1)
					{
						expected = left.Known ? left : up.Known ? up : corner;
					}
					else
					{
						expected = new Movement(Middle(left.X, up.X, corner.X), Middle(left.Y, up.Y, corner.Y), true);
					}
					// and the one it takes for a block passed over (8.4.1.1)
					static bool IsStill(Movement m) => m.Known && m.X == 0 && m.Y == 0;
					var passed = x == 0 || y == 0 || IsStill(left) || IsStill(up) ? still : expected;
					if (Fits(passed))
					{
						unchanged++;
						_row[x] = passed;
						continue;
					}
					bits.Number(unchanged);
					unchanged = 0;
					var best = default(Movement);
					var bestFar = 0;
					void Consider(Movement m)
					{
						if (!m.Known || !Fits(m)) return;
						var far = Math.Abs(m.X - expected.X) + Math.Abs(m.Y - expected.Y);
						if (!best.Known || far < bestFar)
						{
							best = m;
							bestFar = far;
						}
					}
					Consider(expected);
					Consider(still);
					Consider(left);
					Consider(up);
					if (!best.Known)
					{
						if (!scrollFound) FindScroll(now, last, _changedRows, scroll);
						scrollFound = true;
						Consider(scroll[0]);
						Consider(scroll[1]);
					}
					_row[x] = best;
					if (!best.Known)
					{
						Colour(bits, now, x, y, 5);
						continue;
					}
					// moved: P_L0_16x16, in quarters of a pixel of the video
					bits.Number(0);
					bits.SignedNumber(4 * Side * (best.X - expected.X));
					bits.SignedNumber(4 * Side * (best.Y - expected.Y));
					bits.Number(0);
				}
				(_above, _row) = (_row, _above);
			}
			if (unchanged > 0) bits.Number(unchanged);
		}
	}
}
