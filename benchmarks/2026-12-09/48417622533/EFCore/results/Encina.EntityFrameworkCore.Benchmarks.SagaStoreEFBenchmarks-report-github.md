```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.55GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 193.79 μs | 168.09 μs |  9.213 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  74.58 μs |  29.02 μs |  1.591 μs |  0.39 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |  88.01 μs |  21.66 μs |  1.187 μs |  0.45 |    0.02 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 899.50 μs | 261.82 μs | 14.351 μs |  4.65 |    0.20 | 326.75 KB |       31.28 |
