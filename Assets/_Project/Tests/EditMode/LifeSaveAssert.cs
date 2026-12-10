using System.Collections;
using System.Reflection;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 판 세이브 칸이 "새 판 없음" 기본값인지 훑어 보는 확인이에요 (구현계획_저장 S10·S15).
    /// 칸이 null이 아니고, <c>has_*</c>는 false, 가변 길이 목록은 비어 있어야 해요. 고정 길이 배열은 길이만 봐요.
    /// 칸을 더해도 따로 고칠 것 없이 새 칸까지 확인해요.
    /// </summary>
    public static class LifeSaveAssert
    {
        /// <summary>대상 객체의 공개 필드를 재귀로 훑어요.</summary>
        public static void IsFresh(object node, string path = "")
        {
            foreach (FieldInfo field in node.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = field.GetValue(node);
                string name = path + field.Name;
                Assert.That(value, Is.Not.Null, name);
                CheckField(field, value, name);
            }
        }

        private static void CheckField(FieldInfo field, object value, string name)
        {
            if (field.FieldType == typeof(bool) && field.Name.StartsWith("has_"))
            {
                Assert.That((bool)value, Is.False, name);
            }
            else if (value is IList list && !field.FieldType.IsArray)
            {
                Assert.That(list, Is.Empty, name);
            }
            else if (field.FieldType.IsClass && field.FieldType.Namespace == "NthLife.DataModels")
            {
                IsFresh(value, name + ".");
            }
        }
    }
}
