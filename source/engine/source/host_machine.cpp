/* host_machine.cpp - what the computer Chimera runs on says of itself, for a
 * bug report (Help > Report an Issue, chimera issue 277): the processor's name
 * and the memory installed. */

#include "chimera/engine.h"

#include <cstring>
#include <string>

#if defined(__x86_64__) || defined(__i386__)
#include <cpuid.h>
#endif

#ifdef _WIN32
#include <windows.h>
#else
#include <cstdio>
#endif

namespace
{
/* The processor's own name: the 48 bytes of its brand string (cpuid leaves
 * 0x80000002 to 0x80000004), with the spaces some makers pad it with taken
 * off. A processor that is not an x86 has no such string of its own: Linux
 * is asked for its name there, and a Linux that does not know it for the
 * computer's. "" when nothing gives one. */
std::string readCpuName()
{
#if defined(__x86_64__) || defined(__i386__)
	unsigned int a = 0, b = 0, c = 0, d = 0;
	if (__get_cpuid(0x80000000u, &a, &b, &c, &d) == 0 || a < 0x80000004u) return "";
	char brand[49] = {};
	for (unsigned int leaf = 0; leaf < 3; leaf++)
	{
		__get_cpuid(0x80000002u + leaf, &a, &b, &c, &d);
		std::memcpy(brand + leaf * 16 + 0, &a, 4);
		std::memcpy(brand + leaf * 16 + 4, &b, 4);
		std::memcpy(brand + leaf * 16 + 8, &c, 4);
		std::memcpy(brand + leaf * 16 + 12, &d, 4);
	}
	std::string name(brand);
#elif defined(__linux__)
	/* "model name : Apple M5 Pro", on the kernels that say it: many for ARM do not */
	std::string name;
	if (FILE *f = std::fopen("/proc/cpuinfo", "r"))
	{
		char line[512];
		while (name.empty() && std::fgets(line, sizeof line, f) != nullptr)
		{
			const char *colon = std::strchr(line, ':');
			if (colon == nullptr || std::strncmp(line, "model name", 10) != 0) continue;
			name = colon + 1;
			while (!name.empty() && (name.back() == '\n' || name.back() == '\t')) name.pop_back();
		}
		std::fclose(f);
	}
	/* the computer's own name instead, which often says the processor too:
	 * "Apple MacBook Pro (13-inch, M1, 2020)" */
	if (name.empty())
		if (FILE *f = std::fopen("/proc/device-tree/model", "r"))
		{
			char model[256] = {};
			if (std::fread(model, 1, sizeof model - 1, f) > 0) name = model;
			std::fclose(f);
		}
#else
	return "";
#endif
#if defined(__x86_64__) || defined(__i386__) || defined(__linux__)
	const size_t first = name.find_first_not_of(' ');
	if (first == std::string::npos) return "";
	const size_t last = name.find_last_not_of(' ');
	return name.substr(first, last - first + 1);
#else
	return "";
#endif
}
}  // namespace

const char *ce_host_cpu_name(void)
{
	static const std::string name = readCpuName();
	return name.c_str();
}

uint64_t ce_host_memory_total(void)
{
#ifdef _WIN32
	MEMORYSTATUSEX status;
	status.dwLength = sizeof status;
	return GlobalMemoryStatusEx(&status) ? status.ullTotalPhys : 0;
#else
	uint64_t total = 0;
	if (FILE *f = std::fopen("/proc/meminfo", "r"))
	{
		char line[256];
		while (std::fgets(line, sizeof line, f) != nullptr)
		{
			unsigned long long kb = 0;
			if (std::sscanf(line, "MemTotal: %llu kB", &kb) == 1)
			{
				total = static_cast<uint64_t>(kb) * 1024;
				break;
			}
		}
		std::fclose(f);
	}
	return total;
#endif
}
