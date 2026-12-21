using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

using Chimera.Client.Common;
using Chimera.Emulation.Common;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// What the screen shows when no project is open: the Chimera mark, very faint
	/// and colourless, glancing about and blinking now and then - or, when it is
	/// asked to hold still, the same mark as one unmoving picture. It is the idle
	/// screen, so it must cost nothing - the frame is redrawn only while something
	/// is actually moving, and held otherwise. Snow falling over the animated eye
	/// (Config > Display, upstream ef64d66) is the exception: while it falls a new
	/// picture is made every frame, the way snow does not hold still either.
	/// </summary>
	public sealed class IdleEyeVideo : IVideoProvider
	{
		/// <summary>Whether the eye moves at all: false draws the mark once, centred
		/// and wide open, and never changes it.</summary>
		private readonly bool _animated;

		private const int Width = 480;

		private const int Height = 360;

		/// <summary>how bright the mark gets at its brightest pixel, out of 255</summary>
		private const float Opacity = 0.10f;

		/// <summary>the mark's height as a fraction of the screen</summary>
		private const float MarkScale = 0.62f;

		/// <summary>and while it snows, bright enough that a flake behind the mark is plainly hidden by it</summary>
		private const float SnowOpacity = 0.32f;

		/// <summary>the falling snow: how many flakes, the tallest a pile may be on the eye, and
		/// the steepest its sides may stand (both in pixels of the 480 x 360 picture)</summary>
		private const int FlakeCount = 220;

		private const float PileMax = 14f, Repose = 1.2f;

		/// <summary>where the eye is solid enough to hold snow</summary>
		private const float Solid = 0.30f;

		/// <summary>flakes smaller than this fall behind the eye, the rest in front of it</summary>
		private const float BehindRadius = 1.5f;

		/// <summary>
		/// The eye within the mark, in the source art: the central oval and the dark
		/// pupil inside it. It is what moves - as one piece, the way an eye moves -
		/// and the four slabs around it are the face it moves in. These bounds sit in
		/// the gap between the oval and those slabs, so the box holds the oval and
		/// nothing else.
		/// </summary>
		private const float EyeLeft = 62f / 160f;

		private const float EyeRight = 98f / 160f;

		private const float EyeTop = 41f / 160f;

		private const float EyeBottom = 118f / 160f;

		/// <summary>below this the art is pupil rather than iris</summary>
		private const float PupilDarkerThan = 0.35f;

		/// <summary>how far the oval may slide, in source pixels, before it crowds the slabs</summary>
		private const float MaxGaze = 12f;

		private readonly int[] _buffer = new int[Width * Height];

		private readonly Random _rng = new(Seed: 0x0E7E); // "eye"

		/// <summary>the mark without its eye, and the eye alone: source intensity, 0..1</summary>
		private float[] _still;

		private float[] _eye;

		private int _srcSize;

		/// <summary>1 is wide awake, 0 is shut</summary>
		private float _lid = 1f;

		/// <summary>-1 is hard left, +1 is hard right</summary>
		private float _gaze;

		/// <summary>where the eye was last told to look; it eases there on its own</summary>
		private float _gazeTarget;

		/// <summary>frames until the next thing the eye decides to do</summary>
		private int _wait = 120;

		private int _step;

		private int _stepsTotal;

		private Act _doing = Act.Waiting;

		private long _frame;

		private int _drawnKey = -1;

		/// <summary>When snow falls over the eye: never, always, or the week of Christmas
		/// (December 20th to 26th). Only the animated eye gets snow: a picture held still does not fall.</summary>
		public EFallingSnowWhen FallingSnowWhen { get; set; } = EFallingSnowWhen.WeekOfChristmas;

		/// <summary>Whether snow that lands on the eye settles into drifts that follow the eyelid.
		/// The far flakes fall behind the eye either way, and the near ones in front of it.</summary>
		public bool FallingSnowPiles { get; set; } = true;

		/// <summary>The day of the year, 1 for the first of January; the local date, unless a test says otherwise.</summary>
		public Func<int> DayOfYear { get; set; } = static () => DateTime.Now.DayOfYear;

		private sealed class Flake
		{
			public float X, Y, Radius, Speed, Sway, Phase, Rate, Alpha;
		}

		private readonly List<Flake> _flakes = [];

		private readonly Random _flakeRng = new(0x5A0);

		/// <summary>how much of each pixel the eye covers (0..1), the height of the pile in each
		/// column, the snow's own opacity at each pixel, the topmost solid pixel of the eye in
		/// each column (-1 where it has none), and the picture the snow is composed into</summary>
		private readonly float[] _cover = new float[Width * Height];
		private readonly float[] _pile = new float[Width];
		private readonly float[] _snowAlpha = new float[Width * Height];
		private readonly float[] _snowBehind = new float[Width * Height];
		private readonly int[] _surface = new int[Width];
		private readonly int[] _out = new int[Width * Height];

		private bool _wasFalling, _brightEye;

		private enum Act
		{
			Waiting,
			Closing,
			Opening,
		}

		/// <param name="animated">False holds the eye still: it looks straight
		/// ahead, never blinks and never changes brightness, so the same picture
		/// is drawn once and handed back for as long as the screen is idle.</param>
		public IdleEyeVideo(bool animated = true)
		{
			_animated = animated;
			for (var x = 0; x < _surface.Length; x++) _surface[x] = -1;
		}

		/// <summary>
		/// Tells the eye where to look, -1 hard left to +1 hard right. The caller
		/// reports the pointer; the eye does the moving - a quick slide that
		/// settles, the way a glance lands. Off-screen positions just peg the
		/// gaze, which is what an eye watching someone leave the room does. An
		/// eye that was asked to hold still ignores this.
		/// </summary>
		public void LookAt(float gaze)
		{
			if (!_animated) return;
			_gazeTarget = Math.Max(-1f, Math.Min(1f, gaze));
		}

		public int VirtualWidth => Width;

		public int VirtualHeight => Height;

		public int BufferWidth => Width;

		public int BufferHeight => Height;

		public int BackgroundColor => 0;

		public int VsyncNumerator => 60;

		public int VsyncDenominator => 1;

		public int[] GetVideoBuffer()
		{
			if (!_animated)
			{
				// a still eye is one picture, so it is drawn once and the same
				// buffer is handed back until the screen stops being idle
				if (_drawnKey < 0)
				{
					_drawnKey = 0;
					Draw();
				}
				return _buffer;
			}

			var falling = FallingSnowing();
			// the eye is drawn brighter under snow, so it is drawn again when that changes
			if (falling != _brightEye)
			{
				_brightEye = falling;
				_drawnKey = -1;
			}
			// the snow stopped: the eye is drawn again on its own, and the piles go with it
			if (_wasFalling && !falling)
			{
				_wasFalling = false;
				_drawnKey = -1;
				Array.Clear(_pile, 0, _pile.Length);
			}
			Animate();
			// the eye is still most of the time, and a still eye is the same picture:
			// only redraw when what would be drawn has actually changed
			var key = ((int) (_lid * 255f) << 16) | (((int) ((_gaze + 1f) * 127f) & 0xFF) << 8) | Breath();
			if (key != _drawnKey)
			{
				_drawnKey = key;
				Draw();
				FindSurface();
			}
			if (falling)
			{
				// the snow moves every frame, so a picture is made every frame: the eye
				// composed under it, the far flakes behind it and the near ones over it
				_wasFalling = true;
				if (_flakes.Count is 0)
				{
					for (var i = 0; i < FlakeCount; i++)
					{
						var flake = new Flake();
						Spawn(flake, anywhere: true);
						_flakes.Add(flake);
					}
				}
				var piling = FallingSnowPiles;
				Fall(piling);
				Compose(piling);
				return _out;
			}
			return _buffer;
		}

		/// <summary>A slow rise and fall in brightness, so a still eye is not a dead one. 0..15.</summary>
		private int Breath()
			=> (int) (7.5 * (1.0 + Math.Sin(_frame * 2.0 * Math.PI / 420.0)));

		private void Animate()
		{
			_frame++;
			// the pupil follows wherever it was last pointed, easing in so the
			// glance lands rather than teleports; once settled it snaps, the
			// redraw key stops changing, and the idle screen goes back to free
			var d = _gazeTarget - _gaze;
			_gaze = Math.Abs(d) < 0.004f ? _gazeTarget : _gaze + (d * 0.18f);
			switch (_doing)
			{
				case Act.Waiting:
					if (--_wait > 0) break;
					Begin(Act.Closing, _rng.Next(3, 6));
					break;
				case Act.Closing:
					_lid = 1f - Ease();
					if (Done()) Begin(Act.Opening, _rng.Next(4, 8));
					break;
				case Act.Opening:
					_lid = Ease();
					if (Done())
					{
						_lid = 1f;
						// blinks sometimes come in pairs, the way real ones do
						if (_rng.Next(100) < 22) Begin(Act.Closing, _rng.Next(3, 6));
						else Wait();
					}
					break;
			}
		}

		private void Begin(Act act, int steps)
		{
			_doing = act;
			_step = 0;
			_stepsTotal = Math.Max(1, steps);
		}

		private void Wait()
		{
			_doing = Act.Waiting;
			_wait = _rng.Next(90, 320);
		}

		private bool Done()
			=> ++_step >= _stepsTotal;

		private float Ease()
			=> Smooth(Math.Min(1f, (float) _step / _stepsTotal));

		private static float Smooth(float t)
			=> t * t * (3f - (2f * t));

		private void Draw()
		{
			Load();
			Array.Clear(_buffer, 0, _buffer.Length);
			Array.Clear(_cover, 0, _cover.Length);
			if (_lid <= 0.01f) return;

			var mark = Height * MarkScale;
			var left = (Width - mark) / 2f;
			var top = (Height - mark) / 2f;
			var midline = top + (mark / 2f);
			var scale = _srcSize / mark;
			var gaze = _gaze * MaxGaze;
			var bright = 255f * (_brightEye ? SnowOpacity : Opacity) * (0.85f + (Breath() / 100f));

			// the lid squashes the mark towards its midline, so more source rows fall
			// into each drawn row the further it closes: average them, or a closing eye
			// crawls with aliasing
			var rows = Math.Min(8, Math.Max(1, (int) Math.Ceiling(1f / _lid)));
			var y0 = Math.Max(0, (int) (midline - (mark * _lid / 2f)) - 1);
			var y1 = Math.Min(Height - 1, (int) (midline + (mark * _lid / 2f)) + 1);
			var x0 = Math.Max(0, (int) left - 1);
			var x1 = Math.Min(Width - 1, (int) (left + mark) + 1);

			for (var y = y0; y <= y1; y++)
			{
				var rowBase = y * Width;
				for (var x = x0; x <= x1; x++)
				{
					var sx = (x + 0.5f - left) * scale;
					var value = 0f;
					for (var s = 0; s < rows; s++)
					{
						var dy = y + ((s + 0.5f) / rows);
						var sy = ((dy - midline) / _lid) + (mark / 2f);
						sy *= scale;
						value += Sample(_still, sx, sy) + Sample(_eye, sx - gaze, sy);
					}
					value /= rows;
					if (value <= 0.004f) continue;

					var level = (int) (value * bright);
					if (level > 255) level = 255;
					_cover[rowBase + x] = Math.Min(1f, value);
					_buffer[rowBase + x] = unchecked((int) 0xFF000000) | (level << 16) | (level << 8) | level;
				}
			}
		}

		/// <summary>Whether snow is falling over the eye today, by <see cref="FallingSnowWhen"/>.</summary>
		public bool FallingSnowing()
		{
			if (FallingSnowWhen == EFallingSnowWhen.Always) return true;
			return FallingSnowWhen == EFallingSnowWhen.WeekOfChristmas && ChristmasWeek();
		}

		/// <summary>December 20th to 26th: days 354 to 360 of the year.</summary>
		private bool ChristmasWeek()
		{
			var day = DayOfYear();
			return day >= 354 && day <= 360;
		}

		/// <summary>the topmost solid pixel of the eye in each column: what snow lands on</summary>
		private void FindSurface()
		{
			for (var x = 0; x < Width; x++)
			{
				_surface[x] = -1;
				for (var y = 0; y < Height; y++)
				{
					if (_cover[(y * Width) + x] > Solid)
					{
						_surface[x] = y;
						break;
					}
				}
			}
		}

		/// <summary>a flake of a random depth: the near ones are big, bright and quick</summary>
		private void Spawn(Flake f, bool anywhere)
		{
			float Unit() => (float) _flakeRng.NextDouble();

			var depth = (float) Math.Pow(Unit(), 1.5);
			f.Radius = 0.8f + (1.4f * depth);
			f.Speed = 0.5f + (1.1f * depth);
			f.Alpha = 0.45f + (0.55f * depth);
			f.Sway = 2f + (9f * Unit());
			f.Rate = 0.010f + (0.020f * Unit());
			f.Phase = Unit() * (float) (2.0 * Math.PI);
			f.X = Unit() * Width;
			f.Y = anywhere ? Unit() * Height : -f.Radius - (Unit() * 12f);
		}

		/// <summary>where a flake is across the picture, swaying as it falls and wrapped at the edges</summary>
		private static float FlakeX(Flake f)
		{
			var x = f.X + (f.Sway * (float) Math.Sin(f.Phase));
			x %= Width;
			if (x < 0) x += Width;
			return x;
		}

		/// <summary>a flake that lands adds its snow to the columns it covers</summary>
		private void Settle(Flake f)
		{
			var x = FlakeX(f);
			var half = (int) Math.Ceiling(f.Radius);
			var mass = f.Radius * f.Radius * 6f;
			var total = 0f;
			for (var c = ((int) x) - half; c <= ((int) x) + half; c++)
			{
				if (c >= 0 && c < Width && _surface[c] >= 0) total += 1f - (Math.Abs(c + 0.5f - x) / (half + 1f));
			}
			if (total <= 0f) return;
			for (var c = ((int) x) - half; c <= ((int) x) + half; c++)
			{
				if (c >= 0 && c < Width && _surface[c] >= 0)
				{
					_pile[c] = Math.Min(PileMax, _pile[c] + ((mass * (1f - (Math.Abs(c + 0.5f - x) / (half + 1f)))) / total));
				}
			}
		}

		/// <summary>a pile slumps where it is steeper than snow stands, and sheds over an edge</summary>
		private void Relax()
		{
			var forward = (_frame & 1) == 0;
			for (var i = 0; i < Width - 1; i++)
			{
				var x = forward ? i : Width - 2 - i;
				var a = _surface[x] >= 0;
				var b = _surface[x + 1] >= 0;
				if (a && b)
				{
					var topA = _surface[x] - _pile[x];
					var topB = _surface[x + 1] - _pile[x + 1];
					var diff = topB - topA;
					if (Math.Abs(diff) <= Repose) continue;
					var move = (Math.Abs(diff) - Repose) * 0.25f;
					// from the higher to the lower, no more than the higher has
					var from = diff > 0 ? x : x + 1;
					var to = diff > 0 ? x + 1 : x;
					var amount = Math.Min(move, _pile[from]);
					_pile[from] -= amount;
					_pile[to] = Math.Min(PileMax, _pile[to] + amount);
				}
				else if (a != b)
				{
					// over the edge of the eye
					var c = a ? x : x + 1;
					_pile[c] = Math.Max(0f, _pile[c] - 0.12f);
				}
			}
			for (var x = 0; x < Width; x++)
			{
				if (_surface[x] < 0) _pile[x] *= 0.8f;
			}
		}

		/// <summary>one frame of the snow: flakes drift down and sway, and on the eye they land</summary>
		private void Fall(bool piling)
		{
			foreach (var f in _flakes)
			{
				f.Y += f.Speed;
				f.Phase += f.Rate;
				// only a flake in front of the eye can land on it
				if (piling && f.Radius >= BehindRadius)
				{
					var x = FlakeX(f);
					var c = Math.Min(Width - 1, (int) x);
					if (_surface[c] >= 0)
					{
						var top = _surface[c] - _pile[c];
						if (f.Y + (f.Radius * 0.6f) >= top && f.Y < top + 6f)
						{
							Settle(f);
							Spawn(f, anywhere: false);
							continue;
						}
					}
				}
				if (f.Y - f.Radius > Height) Spawn(f, anywhere: false);
			}
			if (piling) Relax();
		}

		/// <summary>the eye and the snow in one picture</summary>
		private void Compose(bool piling)
		{
			Array.Clear(_snowAlpha, 0, _snowAlpha.Length);
			Array.Clear(_snowBehind, 0, _snowBehind.Length);
			foreach (var f in _flakes)
			{
				var x = FlakeX(f);
				// a soft disc, so a flake moves smoothly between pixels; a flake at the edge is
				// drawn again on the other side
				var y0 = Math.Max(0, (int) Math.Floor(f.Y - f.Radius - 1f));
				var y1 = Math.Min(Height - 1, (int) Math.Ceiling(f.Y + f.Radius + 1f));
				for (var wrap = -1; wrap <= 1; wrap++)
				{
					var cx = x + (wrap * Width);
					var x0 = Math.Max(0, (int) Math.Floor(cx - f.Radius - 1f));
					var x1 = Math.Min(Width - 1, (int) Math.Ceiling(cx + f.Radius + 1f));
					for (var py = y0; py <= y1; py++)
					{
						for (var px = x0; px <= x1; px++)
						{
							var dx = (px + 0.5f) - cx;
							var dy = (py + 0.5f) - f.Y;
							var c = Math.Max(0f, Math.Min(1f, f.Radius + 0.5f - (float) Math.Sqrt((dx * dx) + (dy * dy)))) * f.Alpha;
							if (c <= 0f) continue;
							var target = f.Radius < BehindRadius ? _snowBehind : _snowAlpha;
							var i = (py * Width) + px;
							target[i] = target[i] + c - (target[i] * c);
						}
					}
				}
			}
			if (piling)
			{
				// the piles, their sides smoothed so they are drawn as drifts
				for (var x = 0; x < Width; x++)
				{
					if (_surface[x] < 0) continue;
					var left = _pile[Math.Max(0, x - 1)];
					var right = _pile[Math.Min(Width - 1, x + 1)];
					var height = (left + (2f * _pile[x]) + right) / 4f;
					if (height < 0.05f) continue;
					var top = _surface[x] - height;
					for (var y = Math.Max(0, (int) Math.Floor(top)); y < _surface[x]; y++)
					{
						var c = Math.Min(1f, (y + 1f) - top) * 0.92f;
						var i = (y * Width) + x;
						_snowAlpha[i] = _snowAlpha[i] + c - (_snowAlpha[i] * c);
					}
				}
			}
			for (var i = 0; i < _out.Length; i++)
			{
				var eyeLevel = _buffer[i] & 0xFF;
				// the far flakes are behind the eye: where the eye is, it hides them; then the eye, then the near flakes and the piles
				var behind = _snowBehind[i] * (1f - Math.Min(1f, _cover[i] / 0.8f));
				var under = eyeLevel + ((255f - eyeLevel) * behind);
				var level = (int) Math.Min(255f, under + ((255f - under) * _snowAlpha[i]));
				_out[i] = unchecked((int) 0xFF000000) | (level << 16) | (level << 8) | level;
			}
		}

		/// <summary>Bilinear read of a source mask, in source pixels; outside is nothing.</summary>
		private float Sample(float[] mask, float x, float y)
		{
			x -= 0.5f;
			y -= 0.5f;
			var xi = (int) Math.Floor(x);
			var yi = (int) Math.Floor(y);
			if (xi < -1 || yi < -1 || xi >= _srcSize || yi >= _srcSize) return 0f;
			var fx = x - xi;
			var fy = y - yi;
			return (At(mask, xi, yi) * (1f - fx) * (1f - fy))
				+ (At(mask, xi + 1, yi) * fx * (1f - fy))
				+ (At(mask, xi, yi + 1) * (1f - fx) * fy)
				+ (At(mask, xi + 1, yi + 1) * fx * fy);
		}

		private float At(float[] mask, int x, int y)
			=> x < 0 || y < 0 || x >= _srcSize || y >= _srcSize ? 0f : mask[(y * _srcSize) + x];

		/// <summary>
		/// Reads the mark once and splits it in two: the eye - the central oval with
		/// its pupil - which moves, and everything else, which does not. Colour is
		/// dropped here: the idle screen is monochrome on purpose, so the mark reads
		/// as an absence of light rather than as a logo someone left on the screen.
		/// </summary>
		private void Load()
		{
			if (_still is not null) return;

			var art = Properties.Resources.Chimera;
			_srcSize = Math.Min(art.Width, art.Height);
			_still = new float[_srcSize * _srcSize];
			_eye = new float[_srcSize * _srcSize];

			var data = art.LockBits(
				new Rectangle(0, 0, _srcSize, _srcSize),
				ImageLockMode.ReadOnly,
				PixelFormat.Format32bppArgb);
			try
			{
				var row = new byte[data.Stride];
				for (var y = 0; y < _srcSize; y++)
				{
					System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + (y * data.Stride), row, 0, data.Stride);
					var v = y / (float) _srcSize;
					for (var x = 0; x < _srcSize; x++)
					{
						var b = row[x * 4] / 255f;
						var g = row[(x * 4) + 1] / 255f;
						var r = row[(x * 4) + 2] / 255f;
						var a = row[(x * 4) + 3] / 255f;
						if (a <= 0f) continue;

						// keep some of the art's own shading, so the blocks do not
						// flatten into one silhouette
						var lum = (r + g + b) / 3f;
						// keep some of the art's own shading, so the blocks do not
						// flatten into one silhouette
						var shaded = a * (0.40f + (0.45f * lum));
						var u = x / (float) _srcSize;
						if (u is >= EyeLeft and <= EyeRight && v is >= EyeTop and <= EyeBottom)
						{
							// the pupil is the darkest part of the art, and dark cannot
							// be seen against black: on the idle screen it is the
							// BRIGHTEST part, so the oval does not slide about as a
							// hollow ring
							_eye[(y * _srcSize) + x] = lum < PupilDarkerThan ? a * 0.8f : shaded;
						}
						else
						{
							_still[(y * _srcSize) + x] = shaded;
						}
					}
				}
			}
			finally
			{
				art.UnlockBits(data);
			}
		}
	}
}
