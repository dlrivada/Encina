```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   166.9 ns |  36.53 ns |  2.00 ns |  1.16 |    0.01 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |   111.3 ns |   3.37 ns |  0.18 ns |  0.77 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,710.4 ns | 332.13 ns | 18.21 ns | 18.80 |    0.12 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,278.5 ns | 998.16 ns | 54.71 ns | 22.75 |    0.33 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   144.1 ns |   7.37 ns |  0.40 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
