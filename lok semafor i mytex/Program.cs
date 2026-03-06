using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static void Main()
    {
        MatrixMultiplication();
        DivisibleBy7();
        LetterFrequency();

        DatabaseSemaphore();
        RenderFarm();

        Leaderboard();
        InvertedIndex();
        OrdersProcessing();
    }

    static void MatrixMultiplication()
    {
        int n = 100;
        int[,] A = new int[n, n];
        int[,] B = new int[n, n];
        int[,] C = new int[n, n];
        Random r = new Random();
        Mutex mutex = new Mutex();

        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                A[i, j] = r.Next(10);
                B[i, j] = r.Next(10);
            }

        int parts = 4;
        Task[] tasks = new Task[parts];

        for (int p = 0; p < parts; p++)
        {
            int start = p * n / parts;
            int end = (p + 1) * n / parts;

            tasks[p] = Task.Run(() =>
            {
                for (int i = start; i < end; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        int sum = 0;
                        for (int k = 0; k < n; k++)
                            sum += A[i, k] * B[k, j];

                        mutex.WaitOne();
                        C[i, j] = sum;
                        mutex.ReleaseMutex();
                    }
                }
            });
        }

        Task.WaitAll(tasks);

        long total = 0;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                total += C[i, j];

        Console.WriteLine("Matrix first row:");
        for (int j = 0; j < n; j++) Console.Write(C[0, j] + " ");
        Console.WriteLine("\nLast row:");
        for (int j = 0; j < n; j++) Console.Write(C[n - 1, j] + " ");
        Console.WriteLine($"\nSum = {total}");
    }

    static void DivisibleBy7()
    {
        int[] arr = new int[200000];
        Random r = new Random();
        for (int i = 0; i < arr.Length; i++) arr[i] = r.Next(1, 100000);

        List<int> result = new List<int>();
        Mutex mutex = new Mutex();
        int parts = 5;
        Task[] tasks = new Task[parts];

        for (int p = 0; p < parts; p++)
        {
            int start = p * arr.Length / parts;
            int end = (p + 1) * arr.Length / parts;

            tasks[p] = Task.Run(() =>
            {
                for (int i = start; i < end; i++)
                {
                    if (arr[i] % 7 == 0)
                    {
                        mutex.WaitOne();
                        result.Add(arr[i]);
                        mutex.ReleaseMutex();
                    }
                }
            });
        }

        Task.WaitAll(tasks);

        Console.WriteLine($"Count = {result.Count}");
        Console.WriteLine($"Sum = {result.Sum()}");
        Console.WriteLine($"Average = {result.Average()}");
    }

    static void LetterFrequency()
    {
        int[] freq = new int[26];
        Mutex[] mutexes = new Mutex[26];
        for (int i = 0; i < 26; i++) mutexes[i] = new Mutex();

        string[] files = Directory.GetFiles(".", "*.txt").Take(6).ToArray();
        Task[] tasks = new Task[files.Length];

        for (int i = 0; i < files.Length; i++)
        {
            string file = files[i];

            tasks[i] = Task.Run(() =>
            {
                string text = File.ReadAllText(file).ToLower();

                foreach (char c in text)
                {
                    if (c >= 'a' && c <= 'z')
                    {
                        int idx = c - 'a';

                        mutexes[idx].WaitOne();
                        freq[idx]++;
                        mutexes[idx].ReleaseMutex();
                    }
                }
            });
        }

        Task.WaitAll(tasks);

        int total = freq.Sum();

        var top = freq
            .Select((v, i) => new { Letter = (char)('a' + i), Count = v })
            .OrderByDescending(x => x.Count)
            .Take(5);

        foreach (var t in top)
            Console.WriteLine($"{t.Letter} {t.Count} {(t.Count * 100.0 / total):F2}%");
    }

    static void DatabaseSemaphore()
    {
        Semaphore sem = new Semaphore(4, 4);
        int clients = 10;

        Task[] tasks = new Task[clients];
        Random r = new Random();

        for (int i = 0; i < clients; i++)
        {
            int id = i;

            tasks[i] = Task.Run(() =>
            {
                var startWait = DateTime.Now;

                sem.WaitOne();

                var start = DateTime.Now;
                Thread.Sleep(r.Next(500, 1000));

                sem.Release();

                Console.WriteLine($"Client {id} wait {(start - startWait).TotalMilliseconds} ms");
            });
        }

        Task.WaitAll(tasks);
    }

    class Scene
    {
        public string Name;
        public int Complexity;
    }

    static void RenderFarm()
    {
        Semaphore gpu = new Semaphore(4, 4);

        Random r = new Random();
        List<Scene> scenes = new List<Scene>();

        for (int i = 0; i < 15; i++)
            scenes.Add(new Scene { Name = "Scene" + i, Complexity = r.Next(1, 6) });

        Task[] tasks = new Task[scenes.Count];

        for (int i = 0; i < scenes.Count; i++)
        {
            int id = i;

            tasks[i] = Task.Run(() =>
            {
                gpu.WaitOne();

                int time = scenes[id].Complexity * 500;
                Thread.Sleep(time);

                gpu.Release();

                Console.WriteLine($"{scenes[id].Name} rendered in {time} ms");
            });
        }

        Task.WaitAll(tasks);
    }

    static object lockObj = new object();

    static void Leaderboard()
    {
        Dictionary<string, int> scores = new Dictionary<string, int>();
        Random r = new Random();

        for (int i = 0; i < 10; i++)
            scores["Player" + i] = 0;

        Task[] tasks = new Task[10];

        for (int i = 0; i < 10; i++)
        {
            string player = "Player" + i;

            tasks[i] = Task.Run(() =>
            {
                for (int round = 0; round < 5; round++)
                {
                    int pts = r.Next(1, 50);

                    lock (lockObj)
                    {
                        scores[player] += pts;
                    }

                    Thread.Sleep(200);
                }
            });
        }

        Task.WaitAll(tasks);

        var top = scores.OrderByDescending(x => x.Value).Take(5);

        Console.WriteLine("Top players:");
        foreach (var p in top)
            Console.WriteLine($"{p.Key} {p.Value}");
    }

    static void InvertedIndex()
    {
        Dictionary<string, HashSet<string>> index = new Dictionary<string, HashSet<string>>();

        string[] files = Directory.GetFiles(".", "*.txt").Take(6).ToArray();
        Task[] tasks = new Task[files.Length];

        for (int i = 0; i < files.Length; i++)
        {
            string file = files[i];

            tasks[i] = Task.Run(() =>
            {
                var words = File.ReadAllText(file)
                    .ToLower()
                    .Split(' ', '\n', '\r', '.', ',', '!', '?');

                foreach (var w in words)
                {
                    if (w == "") continue;

                    lock (lockObj)
                    {
                        if (!index.ContainsKey(w))
                            index[w] = new HashSet<string>();

                        index[w].Add(file);
                    }
                }
            });
        }

        Task.WaitAll(tasks);

        var top = index.OrderByDescending(x => x.Value.Count).Take(10);

        Console.WriteLine("Most common words:");
        foreach (var t in top)
            Console.WriteLine($"{t.Key} -> {t.Value.Count}");
    }

    class Order
    {
        public int Id;
        public string Product;
        public int Qty;
        public double Price;
    }

    static void OrdersProcessing()
    {
        Dictionary<string, int> stock = new Dictionary<string, int>()
        {
            {"Phone",10},
            {"Laptop",5},
            {"Mouse",20}
        };

        Random r = new Random();

        List<Order> orders = new List<Order>();

        for (int i = 0; i < 20; i++)
        {
            string product = stock.Keys.ElementAt(r.Next(stock.Count));
            orders.Add(new Order
            {
                Id = i,
                Product = product,
                Qty = r.Next(1, 5),
                Price = r.Next(100, 1000)
            });
        }

        bool[] status = new bool[orders.Count];
        Task[] tasks = new Task[orders.Count];

        for (int i = 0; i < orders.Count; i++)
        {
            int id = i;

            tasks[i] = Task.Run(() =>
            {
                var o = orders[id];

                lock (lockObj)
                {
                    if (stock[o.Product] >= o.Qty)
                    {
                        stock[o.Product] -= o.Qty;
                        status[id] = true;
                    }
                    else
                        status[id] = false;
                }
            });
        }

        Task.WaitAll(tasks);

        Console.WriteLine($"Done = {status.Count(x => x)}");
        Console.WriteLine($"Rejected = {status.Count(x => !x)}");

        Console.WriteLine("Stock:");
        foreach (var s in stock)
            Console.WriteLine($"{s.Key} {s.Value}");
    }
}