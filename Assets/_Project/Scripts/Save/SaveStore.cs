using System.IO;
using System.Text;

namespace NthLife.Save
{
    /// <summary>세이브 파일을 읽고 쓰는 곳이에요 (기술 설계 2단계 3-2). 이름은 파일 이름만 받아요.</summary>
    public interface ISaveStore
    {
        /// <summary>파일이 있는지.</summary>
        bool Exists(string name);

        /// <summary>파일 내용을 읽어요.</summary>
        string Read(string name);

        /// <summary>파일에 써요. 있으면 덮어써요.</summary>
        void Write(string name, string text);

        /// <summary>복사해요. 도착 파일이 있으면 덮어써요.</summary>
        void Copy(string from, string to);

        /// <summary>옮겨요. 도착 파일이 있으면 덮어써요.</summary>
        void Move(string from, string to);

        /// <summary>지워요. 없으면 아무것도 안 해요.</summary>
        void Delete(string name);
    }

    /// <summary>
    /// 폴더 안의 파일로 저장해요. 폴더는 Unity의 <c>Application.persistentDataPath</c>를 밖에서 받아요
    /// (NthLife.Core는 UnityEngine을 참조하지 않아요, 기술 설계 2단계 3-1).
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private static readonly Encoding Utf8 = new UTF8Encoding(false);
        private readonly string _folder;

        /// <summary>폴더를 받아 만들어요. 폴더가 없으면 만들어요.</summary>
        public FileSaveStore(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
        }

        /// <inheritdoc />
        public bool Exists(string name) => File.Exists(PathOf(name));

        /// <inheritdoc />
        public string Read(string name) => File.ReadAllText(PathOf(name), Utf8);

        /// <inheritdoc />
        public void Write(string name, string text) => File.WriteAllText(PathOf(name), text, Utf8);

        /// <inheritdoc />
        public void Copy(string from, string to) => File.Copy(PathOf(from), PathOf(to), true);

        /// <inheritdoc />
        public void Move(string from, string to)
        {
            // shortcut: 지우고 옮기는 사이에 꺼지면 save.json이 잠깐 없어요. 그때는 save.bak으로 읽어요 (저장 설계 7장).
            Delete(to);
            File.Move(PathOf(from), PathOf(to));
        }

        /// <inheritdoc />
        public void Delete(string name)
        {
            string path = PathOf(name);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private string PathOf(string name) => Path.Combine(_folder, name);
    }
}
