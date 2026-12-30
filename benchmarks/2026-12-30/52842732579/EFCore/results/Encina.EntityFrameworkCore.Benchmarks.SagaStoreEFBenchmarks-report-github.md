```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   157.71 μs | 203.67 μs | 11.164 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    64.82 μs |  85.63 μs |  4.693 μs |  0.41 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |    79.77 μs |  61.97 μs |  3.397 μs |  0.51 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,117.04 μs | 183.38 μs | 10.051 μs |  7.11 |    0.43 | 326.75 KB |       31.28 |
