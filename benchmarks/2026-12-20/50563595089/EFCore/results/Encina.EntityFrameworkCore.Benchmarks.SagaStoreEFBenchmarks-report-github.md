```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   138.92 μs |  7.869 μs | 11.031 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    55.41 μs |  1.867 μs |  2.556 μs |  0.40 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |    72.50 μs |  2.222 μs |  3.115 μs |  0.52 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,304.99 μs | 16.408 μs | 23.002 μs |  9.44 |    0.66 | 326.86 KB |       31.29 |
