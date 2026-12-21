```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    97.18 ns |  33.16 ns |  1.818 ns |  0.92 |    0.02 |    2 | 0.0037 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    76.26 ns |  37.32 ns |  2.045 ns |  0.72 |    0.02 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,172.33 ns |  60.10 ns |  3.294 ns | 20.51 |    0.14 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,132.22 ns | 243.06 ns | 13.323 ns | 20.13 |    0.17 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   105.94 ns |  14.74 ns |  0.808 ns |  1.00 |    0.00 |    2 | 0.0039 |      - |     336 B |        1.00 |
