```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.15 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | PeriodCount | Mean       | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |-----------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   172.3 ns |  0.77 ns |   1.16 ns |  1.18 |    0.02 |    3 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |   110.2 ns |  0.57 ns |   0.84 ns |  0.76 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,675.5 ns | 12.00 ns |  17.22 ns | 18.40 |    0.26 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,638.5 ns | 84.62 ns | 112.96 ns | 25.02 |    0.82 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   145.4 ns |  1.25 ns |   1.83 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
