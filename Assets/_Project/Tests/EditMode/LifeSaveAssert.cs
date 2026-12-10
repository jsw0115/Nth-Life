using System.Collections;
using System.Collections.Generic;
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

        /// <summary>
        /// 두 저장 값이 모든 공개 칸에서 같은지 훑어요 (배열·목록·중첩 칸 포함). 왕복·되살리기 테스트가 써요.
        /// </summary>
        public static void AreSame(object expected, object actual, string path = "")
        {
            foreach (FieldInfo field in expected.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object left = field.GetValue(expected);
                object right = field.GetValue(actual);
                string name = path + field.Name;
                if (left is IEnumerable sequence && !(left is string))
                {
                    AreSameSequence(sequence, (IEnumerable)right, name);
                }
                else if (field.FieldType.IsClass && field.FieldType != typeof(string))
                {
                    AreSame(left, right, name + ".");
                }
                else
                {
                    Assert.That(right, Is.EqualTo(left), name);
                }
            }
        }

        private static void AreSameSequence(IEnumerable expected, IEnumerable actual, string name)
        {
            List<object> left = ToList(expected);
            List<object> right = ToList(actual);
            Assert.That(right.Count, Is.EqualTo(left.Count), name);
            for (int i = 0; i < left.Count; i++)
            {
                bool nested = left[i] != null && left[i].GetType().IsClass && !(left[i] is string);
                if (nested)
                {
                    AreSame(left[i], right[i], name + "[" + i + "].");
                }
                else
                {
                    Assert.That(right[i], Is.EqualTo(left[i]), name + "[" + i + "]");
                }
            }
        }

        private static List<object> ToList(IEnumerable sequence)
        {
            var items = new List<object>();
            foreach (object item in sequence)
            {
                items.Add(item);
            }

            return items;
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
