```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 121.10 μs | 161.75 μs |  8.866 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  51.94 μs |  97.00 μs |  5.317 μs |  0.43 |    0.05 |    3.2 KB |        0.30 |
| UpdateAsync        |  59.99 μs |  37.65 μs |  2.064 μs |  0.50 |    0.03 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 916.94 μs | 940.23 μs | 51.537 μs |  7.60 |    0.61 | 328.38 KB |       31.20 |
