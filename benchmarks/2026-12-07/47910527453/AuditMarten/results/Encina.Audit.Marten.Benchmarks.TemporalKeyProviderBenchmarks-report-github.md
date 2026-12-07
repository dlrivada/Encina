```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    88.64 ns |    13.97 ns |  0.766 ns |  1.24 |    0.02 |    3 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    55.21 ns |    27.97 ns |  1.533 ns |  0.77 |    0.02 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 1,458.75 ns |    67.87 ns |  3.720 ns | 20.47 |    0.20 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,171.69 ns | 1,182.51 ns | 64.817 ns | 30.47 |    0.84 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    71.27 ns |    14.41 ns |  0.790 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
