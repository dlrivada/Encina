```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   180.06 μs | 624.42 μs | 34.227 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    61.52 μs |  80.58 μs |  4.417 μs |  0.35 |    0.06 |   3.18 KB |        0.30 |
| UpdateAsync        |    92.83 μs | 192.53 μs | 10.553 μs |  0.53 |    0.10 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,295.35 μs | 183.51 μs | 10.059 μs |  7.38 |    1.25 | 326.75 KB |       31.28 |
