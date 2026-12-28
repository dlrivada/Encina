```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 194.15 μs | 275.78 μs | 15.117 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  90.52 μs | 368.62 μs | 20.205 μs |  0.47 |    0.10 |   3.18 KB |        0.30 |
| UpdateAsync        |  89.36 μs |  55.85 μs |  3.061 μs |  0.46 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 938.14 μs | 193.89 μs | 10.628 μs |  4.85 |    0.32 | 326.75 KB |       31.28 |
