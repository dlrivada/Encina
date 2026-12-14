```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   130.59 ns |    25.583 ns |   1.402 ns |  0.97 |    0.01 |    2 | 0.0036 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    94.15 ns |    10.002 ns |   0.548 ns |  0.70 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,879.57 ns |    46.815 ns |   2.566 ns | 21.49 |    0.07 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,457.68 ns | 6,509.662 ns | 356.817 ns | 18.34 |    2.31 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   134.00 ns |     8.765 ns |   0.480 ns |  1.00 |    0.00 |    2 | 0.0038 |      - |     336 B |        1.00 |
