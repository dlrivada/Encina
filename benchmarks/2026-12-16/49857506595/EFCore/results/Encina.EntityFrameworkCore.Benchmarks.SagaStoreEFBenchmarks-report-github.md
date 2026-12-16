```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 140.52 μs | 309.86 μs | 16.985 μs |  1.00 |    0.00 |  10.55 KB |        1.00 |
| AddAsync           |  52.00 μs |  97.15 μs |  5.325 μs |  0.37 |    0.05 |   3.18 KB |        0.30 |
| UpdateAsync        |  68.10 μs |  51.57 μs |  2.827 μs |  0.49 |    0.06 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 903.60 μs |  49.54 μs |  2.716 μs |  6.50 |    0.72 | 326.75 KB |       30.96 |
