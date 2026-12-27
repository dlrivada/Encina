```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.3 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |  88.11 μs |  6.064 μs |  8.501 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  23.06 μs |  2.552 μs |  3.578 μs |  0.26 |    0.05 |   3.18 KB |        0.30 |
| UpdateAsync        |  33.80 μs |  4.888 μs |  7.165 μs |  0.39 |    0.09 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 637.31 μs | 15.642 μs | 22.433 μs |  7.30 |    0.71 | 326.75 KB |       31.28 |
