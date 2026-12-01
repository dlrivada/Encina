```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    90.34 ns |  35.900 ns |  1.968 ns |  1.15 |    0.05 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    54.74 ns |   4.257 ns |  0.233 ns |  0.69 |    0.03 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 1,557.48 ns | 624.918 ns | 34.254 ns | 19.76 |    0.90 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,373.21 ns | 710.770 ns | 38.960 ns | 30.11 |    1.32 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    78.95 ns |  67.638 ns |  3.707 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
