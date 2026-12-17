```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    92.98 ns |   4.482 ns |  0.246 ns |  0.97 |    0.01 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    71.70 ns |  15.117 ns |  0.829 ns |  0.75 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,075.42 ns | 629.901 ns | 34.527 ns | 21.73 |    0.34 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,788.51 ns | 833.685 ns | 45.697 ns | 29.20 |    0.45 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    95.50 ns |  12.283 ns |  0.673 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
