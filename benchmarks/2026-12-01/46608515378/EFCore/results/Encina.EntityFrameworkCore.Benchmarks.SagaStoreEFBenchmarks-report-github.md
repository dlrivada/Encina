```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   149.61 μs | 288.53 μs | 15.815 μs |  1.00 |    0.00 |  10.64 KB |        1.00 |
| AddAsync           |    60.47 μs | 102.96 μs |  5.644 μs |  0.41 |    0.05 |   3.27 KB |        0.31 |
| UpdateAsync        |    75.31 μs |  30.60 μs |  1.677 μs |  0.51 |    0.05 |   5.64 KB |        0.53 |
| GetStuckSagasAsync | 1,415.73 μs |  96.55 μs |  5.292 μs |  9.53 |    0.84 | 335.49 KB |       31.53 |
