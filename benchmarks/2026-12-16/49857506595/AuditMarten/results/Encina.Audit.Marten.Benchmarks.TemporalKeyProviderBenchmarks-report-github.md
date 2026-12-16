```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   132.77 ns |    23.044 ns |   1.263 ns |  0.97 |    0.01 |    2 | 0.0124 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    96.77 ns |     1.597 ns |   0.088 ns |  0.71 |    0.00 |    1 | 0.0063 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,788.33 ns |   170.310 ns |   9.335 ns | 20.33 |    0.12 |    3 | 0.0954 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,396.66 ns | 5,335.898 ns | 292.479 ns | 24.77 |    1.85 |    4 | 0.0305 | 0.0267 |     832 B |        2.48 |
| GetExistingKey         | 12          |   137.14 ns |    13.994 ns |   0.767 ns |  1.00 |    0.00 |    2 | 0.0134 |      - |     336 B |        1.00 |
