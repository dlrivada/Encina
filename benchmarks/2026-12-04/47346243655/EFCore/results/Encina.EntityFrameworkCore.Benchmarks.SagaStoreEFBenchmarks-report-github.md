```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   245.65 μs | 224.40 μs | 12.300 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    75.17 μs | 133.85 μs |  7.337 μs |  0.31 |    0.03 |    3.2 KB |        0.30 |
| UpdateAsync        |   114.87 μs | 460.66 μs | 25.250 μs |  0.47 |    0.09 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,216.26 μs | 453.70 μs | 24.869 μs |  4.96 |    0.23 | 328.49 KB |       31.22 |
