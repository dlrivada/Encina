```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 185.73 μs | 238.16 μs | 13.054 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  85.97 μs | 178.64 μs |  9.792 μs |  0.46 |    0.05 |   3.18 KB |        0.30 |
| UpdateAsync        |  85.42 μs |  23.78 μs |  1.303 μs |  0.46 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 914.20 μs | 390.84 μs | 21.423 μs |  4.94 |    0.32 | 326.75 KB |       31.28 |
