```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   160.44 ns |     7.740 ns |   0.424 ns |  1.05 |    0.00 |    2 | 0.0036 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    96.70 ns |    38.654 ns |   2.119 ns |  0.63 |    0.01 |    1 | 0.0012 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,998.00 ns |   506.592 ns |  27.768 ns | 19.62 |    0.16 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,704.64 ns | 5,381.200 ns | 294.962 ns | 17.70 |    1.67 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   152.79 ns |     5.884 ns |   0.323 ns |  1.00 |    0.00 |    2 | 0.0038 |      - |     336 B |        1.00 |
