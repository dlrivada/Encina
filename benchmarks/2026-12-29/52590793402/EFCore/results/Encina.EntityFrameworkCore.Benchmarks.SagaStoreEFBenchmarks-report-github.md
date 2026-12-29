```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 184.31 μs | 245.86 μs | 13.476 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  71.80 μs |  17.77 μs |  0.974 μs |  0.39 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |  86.27 μs |  29.91 μs |  1.639 μs |  0.47 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 911.92 μs | 204.88 μs | 11.230 μs |  4.96 |    0.31 | 327.06 KB |       31.31 |
