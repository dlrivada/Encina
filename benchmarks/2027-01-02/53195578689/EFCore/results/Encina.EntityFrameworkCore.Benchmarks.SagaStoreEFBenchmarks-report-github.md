```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   151.98 μs | 316.05 μs | 17.324 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    65.88 μs | 107.61 μs |  5.899 μs |  0.44 |    0.05 |   3.18 KB |        0.30 |
| UpdateAsync        |    75.36 μs |  49.18 μs |  2.696 μs |  0.50 |    0.05 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,309.59 μs | 115.54 μs |  6.333 μs |  8.69 |    0.83 | 326.75 KB |       31.28 |
