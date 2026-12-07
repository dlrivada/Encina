```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 121.37 μs | 132.01 μs |  7.236 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  47.62 μs |  46.15 μs |  2.530 μs |  0.39 |    0.03 |    3.2 KB |        0.30 |
| UpdateAsync        |  59.59 μs |  51.08 μs |  2.800 μs |  0.49 |    0.03 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 902.63 μs | 673.11 μs | 36.895 μs |  7.46 |    0.48 | 328.38 KB |       31.20 |
