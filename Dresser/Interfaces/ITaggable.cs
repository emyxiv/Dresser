
using System.Collections.Generic;

using Dresser.Models;

namespace Dresser.Interfaces {
    public interface ITaggable {

        abstract HashSet<Tag> Tags();
        abstract bool DrawTags(bool leadLineBreak, bool interactive, out Tag? clickedTag, string extraLabel);
        abstract void DrawTags();

    }

}
