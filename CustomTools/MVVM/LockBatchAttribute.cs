using System;

namespace CustomControl
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class LockBatchAttribute : Attribute
    {
        public LockBatchAttribute(string tag)
        {
            Tag = tag;
        }

        public string Tag { get; set; }
    }
}
