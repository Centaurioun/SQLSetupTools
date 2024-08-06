using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace SQLReg;

public static class RegistryExtensions
{
	[Flags]
	public enum RegistryAccessMask
	{
		QueryValue = 0x0001,
		SetValue = 0x0002,
		CreateSubKey = 0x0004,
		EnumerateSubKeys = 0x0008,
		WoW6432 = 0x0200,
		Wow6464 = 0x0100,
		Read = 0x20019
	}

	public enum RegistryHiveType
	{
		X86,
		X64
	}

	private static readonly Dictionary<RegistryHive, UIntPtr> HiveKeys = new()
	{
		{ RegistryHive.ClassesRoot, new UIntPtr(0x80000000u) },
		{ RegistryHive.CurrentConfig, new UIntPtr(0x80000005u) },
		{ RegistryHive.CurrentUser, new UIntPtr(0x80000001u) },
		{ RegistryHive.LocalMachine, new UIntPtr(0x80000002u) },
		{ RegistryHive.PerformanceData, new UIntPtr(0x80000004u) },
		{ RegistryHive.Users, new UIntPtr(0x80000003u) }
	};

	private static readonly Dictionary<RegistryHiveType, RegistryAccessMask> AccessMasks = new()
	{
		{ RegistryHiveType.X64, RegistryAccessMask.Wow6464 },
		{ RegistryHiveType.X86, RegistryAccessMask.WoW6432 }
	};

	[DllImport("advapi32.dll", CharSet = CharSet.Auto)]
	public static extern int RegOpenKeyEx(
		UIntPtr hKey,
		string subKey,
		uint ulOptions,
		uint samDesired,
		out IntPtr hkResult);

	public static RegistryKey OpenBaseKey(RegistryHive registryHive, RegistryHiveType registryType)
	{
		var hiveKey = HiveKeys[registryHive];
		if (Environment.OSVersion.Platform == PlatformID.Win32NT && Environment.OSVersion.Version.Major > 5)
		{
			var flags = RegistryAccessMask.QueryValue | RegistryAccessMask.EnumerateSubKeys |
			            RegistryAccessMask.SetValue | RegistryAccessMask.CreateSubKey | AccessMasks[registryType];
			var result = RegOpenKeyEx(hiveKey, string.Empty, 0, (uint)flags, out var keyHandlePointer);
			if (result == 0)
			{
				var safeRegistryHandleType =
					typeof(SafeHandleZeroOrMinusOneIsInvalid).Assembly.GetType(
						"Microsoft.Win32.SafeHandles.SafeRegistryHandle");
				var safeRegistryHandleConstructor = safeRegistryHandleType.GetConstructor(
					BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(IntPtr), typeof(bool) },
					null); // .NET < 4
				if (safeRegistryHandleConstructor == null)
					safeRegistryHandleConstructor = safeRegistryHandleType.GetConstructor(
						BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(IntPtr), typeof(bool) },
						null); // .NET >= 4
				var keyHandle = safeRegistryHandleConstructor.Invoke(new object[] { keyHandlePointer, true });
				var net3Constructor = typeof(RegistryKey).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
					null, new[] { safeRegistryHandleType, typeof(bool) }, null);
				var net4Constructor = typeof(RegistryKey).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
					null, new[] { typeof(IntPtr), typeof(bool), typeof(bool), typeof(bool), typeof(bool) }, null);
				object key;
				if (net4Constructor != null)
				{
					key = net4Constructor.Invoke(new object[]
						{ keyHandlePointer, true, false, false, hiveKey == HiveKeys[RegistryHive.PerformanceData] });
				}
				else if (net3Constructor != null)
				{
					key = net3Constructor.Invoke(new[] { keyHandle, true });
				}
				else
				{
					var keyFromHandleMethod = typeof(RegistryKey).GetMethod("FromHandle",
						BindingFlags.Static | BindingFlags.Public, null, new[] { safeRegistryHandleType }, null);
					key = keyFromHandleMethod.Invoke(null, new[] { keyHandle });
				}

				var field = typeof(RegistryKey).GetField("keyName", BindingFlags.Instance | BindingFlags.NonPublic);
				if (field != null)
					field.SetValue(key, string.Empty);
				return (RegistryKey)key;
			}

			if (result == 2) // The key does not exist.
				return null;

			throw new Win32Exception(result);
		}

		throw new PlatformNotSupportedException("The platform or operating system must be Windows XP or later.");
	}
}