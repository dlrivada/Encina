```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 128.89 μs | 218.44 μs | 11.974 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  50.24 μs | 104.00 μs |  5.701 μs |  0.39 |    0.05 |    3.2 KB |        0.30 |
| UpdateAsync        |  61.69 μs |  81.63 μs |  4.474 μs |  0.48 |    0.05 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 882.50 μs | 175.74 μs |  9.633 μs |  6.89 |    0.57 | 328.69 KB |       31.23 |
