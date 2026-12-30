```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.89GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           | 181.89 μs | 175.13 μs | 9.600 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  78.80 μs | 152.63 μs | 8.366 μs |  0.43 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |  92.20 μs | 113.51 μs | 6.222 μs |  0.51 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 896.46 μs |  72.00 μs | 3.947 μs |  4.94 |    0.23 | 326.87 KB |       31.29 |
