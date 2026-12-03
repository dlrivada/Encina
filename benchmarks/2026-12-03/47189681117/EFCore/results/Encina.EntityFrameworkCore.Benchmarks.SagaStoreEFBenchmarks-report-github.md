```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 119.27 μs | 184.43 μs | 10.109 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  46.33 μs |  38.58 μs |  2.115 μs |  0.39 |    0.03 |    3.2 KB |        0.30 |
| UpdateAsync        |  58.87 μs |  39.58 μs |  2.170 μs |  0.50 |    0.04 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 880.49 μs |  50.72 μs |  2.780 μs |  7.42 |    0.57 | 328.69 KB |       31.23 |
