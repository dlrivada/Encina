```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           |   162.43 μs | 178.39 μs | 9.778 μs |  1.00 |    0.00 |  10.55 KB |        1.00 |
| AddAsync           |    57.00 μs |  65.80 μs | 3.607 μs |  0.35 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |    72.70 μs |  23.39 μs | 1.282 μs |  0.45 |    0.02 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,260.70 μs |  97.24 μs | 5.330 μs |  7.78 |    0.40 | 326.75 KB |       30.96 |
