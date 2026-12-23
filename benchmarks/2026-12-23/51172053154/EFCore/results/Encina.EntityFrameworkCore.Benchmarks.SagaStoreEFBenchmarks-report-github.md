```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 117.26 μs |  55.84 μs |  3.061 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  47.35 μs |  40.52 μs |  2.221 μs |  0.40 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |  62.13 μs |  74.63 μs |  4.091 μs |  0.53 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 911.37 μs | 695.88 μs | 38.143 μs |  7.78 |    0.33 | 326.75 KB |       31.28 |
