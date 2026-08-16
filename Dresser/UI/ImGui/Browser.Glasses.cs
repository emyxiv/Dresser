using System.Linq;

using Dresser.Models;

namespace Dresser.Gui
{
	public partial class GearBrowser
	{

		private void DrawGlasses() {
			var glassesList = InventoryGlasses.GetData().ToList();
			DrawItems(glassesList, glassesList.Count);
		}
	}
}