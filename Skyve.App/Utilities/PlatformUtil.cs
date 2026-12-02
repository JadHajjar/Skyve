using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Skyve.App.Utilities;
public static class PlatformUtil
{
	/// <summary>
	/// Websites Skyve links to, or that are part of the game's ecosystem, which open without asking first.
	/// Subdomains of these are trusted as well.
	/// </summary>
	private static readonly string[] _trustedDomains =
	[
		"paradoxplaza.com",
		"paradoxinteractive.com",
		"paradoxwikis.com",
		"skyve-mod.com",
		"steamcommunity.com",
		"steampowered.com",
		"steamstatic.com",
		"github.com",
		"discord.com",
		"discord.gg",
		"youtube.com",
		"youtu.be",
		"crowdin.com",
		"icons8.com",
	];

	/// <summary>
	/// Opens links found in content, like mod descriptions, inside the app when possible (e.g. a mod or creator page).
	/// Returns true when the link was handled.
	/// </summary>
	public static Func<string, bool>? InAppLinkHandler { get; set; }

	/// <summary>
	/// Opens a link found in content, like a mod's description or links, inside the app when it leads to a page
	/// the app can show, otherwise in the browser.
	/// </summary>
	public static void OpenContentLink(string? url)
	{
		if (url is null or "")
		{
			return;
		}

		try
		{
			if (InAppLinkHandler?.Invoke(url) == true)
			{
				return;
			}
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, $"Failed to open the URL in the app: '{url}'");
		}

		OpenUrl(url);
	}

	public static void OpenUrl(string? url)
	{
		try
		{
			if (url is null or "")
			{
				return;
			}

			if (!ConfirmExternalLink(url))
			{
				return;
			}

			if (ServiceCenter.Get<ISettings>().UserSettings.OpenLinksInBrowser)
			{
				Process.Start(url);
				return;
			}

			var domain = Regex.Match(url, @"^(?:https?:\/\/)?(?:[^@\n]+@)?(?:www\.)?([^:\/\n?]+)").Groups[1].Value;

			if (domain.Contains("store.steam", StringComparison.OrdinalIgnoreCase))
			{
				if (ExecuteSteam("steam://store/" + Regex.Match(url, "\\d+$").Value))
				{
					return;
				}
			}
			else if (domain.Contains("steam", StringComparison.OrdinalIgnoreCase))
			{
				if (ExecuteSteam("steam://openurl/" + url))
				{
					return;
				}
			}

			Process.Start(url);
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, $"Failed to open the URL: '{url}'");
		}
	}

	/// <summary>
	/// Links to websites that aren't trusted ask for confirmation first, showing the website's domain,
	/// since links in mod descriptions and creator profiles can lead anywhere.
	/// </summary>
	private static bool ConfirmExternalLink(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) && !Uri.TryCreate("https://" + url, UriKind.Absolute, out uri))
		{
			return true;
		}

		if (uri.Scheme is "steam")
		{
			return true;
		}

		var isWeb = uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
		var host = uri.Host.ToLowerInvariant();

		if (isWeb && _trustedDomains.Any(x => host == x || host.EndsWith("." + x)))
		{
			return true;
		}

		// Links that aren't websites show their whole address instead, as they could open anything
		var domain = isWeb && !string.IsNullOrEmpty(host) ? (host.StartsWith("www.") ? host.Substring(4) : host) : url;
		var form = Program.MainForm;
		var result = DialogResult.None;

		void Show()
		{
			result = MessagePrompt.Show(Locale.ExternalLinkWarning.Format(domain) + "\r\n\r\n" + Locale.ExternalLinkQuestion, Locale.ExternalLinkTitle, PromptButtons.YesNo, PromptIcons.Warning, form: form);
		}

		if (form is not null && form.InvokeRequired)
		{
			form.Invoke(Show);
		}
		else
		{
			Show();
		}

		return result == DialogResult.Yes;
	}

	public static bool ExecuteSteam(string args)
	{
		var file = ServiceCenter.Get<ILocationService>().SteamPathWithExe;

		if (!CrossIO.FileExists(file))
		{
			return false;
		}

		ServiceCenter.Get<IIOUtil>().Execute(file, args);

		return true;
	}

	public static void OpenFolder(string? folder)
	{
		try
		{
			if (folder is null or "")
			{
				return;
			}

			folder = folder.FormatPath();

			if (CrossIO.FileExists(folder))
			{
				OpenFileInFolder(folder);
				return;
			}

			if (!Directory.Exists(folder))
			{
				ServiceCenter.Get<ILogger>().Error($"Failed to open the folder: '{folder}' | Directory not found");
				return;
			}

			_ = (char.IsLetter(folder[0]) ? Platform.Windows : CrossIO.CurrentPlatform) switch
			{
				Platform.MacOSX => Process.Start("/bin/zsh", $"-c \" open -R '{Directory.EnumerateFiles(folder).FirstOrDefault()?.FormatPath() ?? folder}' \""),
				Platform.Linux => Process.Start("/usr/bin/bash", $"-c \" xdg-open '{folder}' \""),
				Platform.Windows or _ => Process.Start(folder),
			};
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, $"Failed to open the folder: '{folder}'");
		}
	}

	private static void OpenFileInFolder(string file)
	{
		try
		{
			_ = (char.IsLetter(file[0]) ? Platform.Windows : CrossIO.CurrentPlatform) switch
			{
				Platform.MacOSX => Process.Start("/bin/zsh", $"-c \" open -R '{file}' \""),
				Platform.Linux => Process.Start("/usr/bin/bash", $"-c \" xdg-open '{Path.GetDirectoryName(file).FormatPath()}' \""),
				Platform.Windows or _ => Process.Start("explorer.exe", $"/select, \"{file}\""),
			};
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, $"Failed to open the file: '{file}'");
		}
	}

	public static void SetFileInClipboard(string path)
	{
		SystemsProgram.MainForm.TryInvoke(() =>
		{
			if (CrossIO.CurrentPlatform is not Platform.Windows)
			{
				if (path[0] is 'c' or 'C')
				{
					var file = CrossIO.Combine(ServiceCenter.Get<ILocationService>().SkyveDataPath, ".SupportLogs", Path.GetFileName(path));

					CrossIO.CopyFile(path, file, true);

					path = file;
				}

				path = $"file://{ServiceCenter.Get<IIOUtil>().ToRealPath(path)}";
			}

			Clipboard.SetData(DataFormats.FileDrop, new[] { path });
		});
	}
}
