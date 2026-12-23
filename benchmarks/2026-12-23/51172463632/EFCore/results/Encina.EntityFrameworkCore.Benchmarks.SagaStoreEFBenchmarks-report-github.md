```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 191.77 μs |  86.04 μs |  4.716 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  83.45 μs | 191.39 μs | 10.491 μs |  0.44 |    0.05 |   3.18 KB |        0.30 |
| UpdateAsync        |  88.37 μs |  29.44 μs |  1.614 μs |  0.46 |    0.01 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 896.14 μs | 367.21 μs | 20.128 μs |  4.67 |    0.13 | 326.75 KB |       31.28 |
