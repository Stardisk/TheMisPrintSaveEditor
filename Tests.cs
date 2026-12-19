using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Web.Script.Serialization;

class Tests
{
    static void Check(bool ok) { if (!ok) throw new Exception("Test failed"); }
    static void Main(string[] args)
    {
        Book.LoadGame(args[0]);
        Book.Core.GetType("Egg.Core.EggBook",true).GetMethod("Configure").Invoke(null,new object[]{100000});
        string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
        string path = Path.Combine(dir,"synthetic.json");
        try
        {
            dynamic state = Activator.CreateInstance(Book.Core.GetType("Egg.Core.GameState",true));
            state.NewBook(3456789, 1, DateTime.UtcNow.Ticks);
            for (int n=1; n<=2; n++)
            {
                if (n==2) state.Strike(1);
                var data = state.ToSave();
                string json = new JavaScriptSerializer().Serialize(data);
                json = json.Insert(1, "\"future\":[true,1.2500], ");
                File.WriteAllText(path, Book.Codec("Scramble",json));
                var before = File.ReadAllBytes(path);
                var book = new Book(path);
                Check(book.Page==34568 && book.Word==data.oddWord && book.CanMove);
                var backup = book.Move();
                Check(File.ReadAllBytes(backup).SequenceEqual(before));
                var after = Book.Codec("Unscramble",File.ReadAllText(path));
                Check(after == json.Replace("\"oddIndex\":3456789","\"oddIndex\":"+n));
                var moved = new Book(path);
                Check(!moved.CanMove && moved.Page==1);
                if (n==1 && args.Length==2) File.Copy(path,args[1]);
            }
            state.NewBook(2345, 0, DateTime.UtcNow.Ticks);
            File.WriteAllText(path,Book.Codec("Scramble",new JavaScriptSerializer().Serialize(state.ToSave())));
            var stale = new Book(path);
            File.WriteAllText(path, "invalid");
            try { stale.Move(); throw new Exception("Overwrote external changes"); } catch(IOException) {}
            Check(File.ReadAllText(path)=="invalid");
            try { new Book(path); throw new Exception("Accepted invalid file"); } catch(InvalidDataException) {}
            Console.WriteLine("PASS: synthetic saves, backup, exact JSON, game codec, stale and invalid files");
        }
        finally
        {
            foreach(string file in Directory.GetFiles(dir)) File.Delete(file);
            Directory.Delete(dir);
        }
    }
}
