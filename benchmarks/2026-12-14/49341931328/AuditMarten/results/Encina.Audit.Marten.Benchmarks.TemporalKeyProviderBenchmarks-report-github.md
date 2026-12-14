```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   113.31 ns |    15.296 ns |   0.838 ns |  0.96 |    0.01 |    1 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    95.61 ns |    29.504 ns |   1.617 ns |  0.81 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,523.78 ns |   323.624 ns |  17.739 ns | 21.45 |    0.14 |    2 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,131.79 ns | 2,212.152 ns | 121.256 ns | 26.62 |    0.89 |    3 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   117.67 ns |     5.446 ns |   0.298 ns |  1.00 |    0.00 |    1 | 0.0200 |      - |     336 B |        1.00 |
