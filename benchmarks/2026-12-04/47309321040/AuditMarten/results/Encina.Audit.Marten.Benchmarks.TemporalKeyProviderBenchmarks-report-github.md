```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   130.97 ns |    11.28 ns |  0.618 ns |  1.22 |    0.01 |    3 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    84.81 ns |    33.24 ns |  1.822 ns |  0.79 |    0.02 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,120.24 ns |   546.87 ns | 29.976 ns | 19.82 |    0.27 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,872.39 ns | 1,699.90 ns | 93.177 ns | 26.85 |    0.77 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   106.99 ns |    14.42 ns |  0.790 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
