using System.Linq;

using Dresser.Models;

namespace Dresser.Gui
{
	public partial class GearBrowser
	{

		private void DrawHairStyles() {
			var hairList = InventoryHairStyle.GetDataCurrent().ToList();
			DrawItems(hairList, hairList.Count);
		}
	}
}