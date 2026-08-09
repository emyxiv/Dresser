using System;
using System.Threading.Tasks;

using Dresser.Interop.Agents;
using Dresser.Logic;

namespace Dresser.Extensions {
	internal static class DresserExtensions {

		/// <summary>
		/// Waits until the states are acceptable
		/// PreviewAgent is unsafe so we need to store this logic somewhere else...
		/// </summary>
		public static void WaitForHalfStartedState(this PreviewAgent previewAgent, Action callback) {
			Task.Run(async delegate {
				while (!previewAgent.IsAgentInHalfStartedState() && !previewAgent.HasOpenBeenCancelled()) {
					PluginLog.Debug($"WaitForHalfStartedState waiting 50 more ms");
					await Task.Delay(50);
				}
				// when it's over we wait a little more...
				await Task.Delay(250);

				// it's now the right state, we continue
				callback.Invoke();
			});
		}
	}
}
