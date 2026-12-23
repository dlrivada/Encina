```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    92.08 ns |    86.100 ns |  4.719 ns |  0.94 |    0.04 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    70.77 ns |    20.330 ns |  1.114 ns |  0.72 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,143.24 ns | 1,714.030 ns | 93.952 ns | 21.90 |    0.83 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,889.61 ns | 1,474.192 ns | 80.805 ns | 29.52 |    0.72 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    97.88 ns |     4.343 ns |  0.238 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
