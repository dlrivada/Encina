```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   168.1 ns |  32.96 ns |  1.81 ns |  1.16 |    0.02 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |   110.3 ns |   7.24 ns |  0.40 ns |  0.76 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,775.2 ns | 310.07 ns | 17.00 ns | 19.22 |    0.24 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,299.9 ns | 611.90 ns | 33.54 ns | 22.86 |    0.32 |    3 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   144.4 ns |  33.55 ns |  1.84 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
