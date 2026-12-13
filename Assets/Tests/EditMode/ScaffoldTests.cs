using DnD4e.Core;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    public class ScaffoldTests
    {
        [Test]
        public void CoreAssembly_IsReferencedAndLoads()
        {
            Assert.AreEqual("DnD4e.Core", typeof(CoreAssembly).Assembly.GetName().Name);
            Assert.AreEqual(CoreAssembly.Name, typeof(CoreAssembly).Assembly.GetName().Name);
        }
    }
}
