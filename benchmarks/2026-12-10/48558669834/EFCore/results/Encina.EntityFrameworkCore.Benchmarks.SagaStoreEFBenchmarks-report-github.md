```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   169.43 μs | 344.53 μs | 18.885 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    59.36 μs |  65.23 μs |  3.575 μs |  0.35 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |    74.88 μs |  49.21 μs |  2.697 μs |  0.45 |    0.05 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,359.90 μs | 428.59 μs | 23.492 μs |  8.09 |    0.80 | 327.06 KB |       31.31 |
