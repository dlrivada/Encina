```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   179.24 μs | 206.53 μs | 11.321 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    70.72 μs |  79.01 μs |  4.331 μs |  0.40 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |    93.57 μs | 266.42 μs | 14.603 μs |  0.52 |    0.08 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,173.42 μs | 750.39 μs | 41.131 μs |  6.56 |    0.42 | 326.75 KB |       31.28 |
