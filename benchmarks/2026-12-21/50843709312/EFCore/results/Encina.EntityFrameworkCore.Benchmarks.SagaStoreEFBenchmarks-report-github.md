```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 170.98 μs | 121.10 μs |  6.638 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  72.67 μs |  35.39 μs |  1.940 μs |  0.43 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        | 102.46 μs | 263.22 μs | 14.428 μs |  0.60 |    0.08 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 995.84 μs | 106.65 μs |  5.846 μs |  5.83 |    0.20 | 326.75 KB |       31.28 |
