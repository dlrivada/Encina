```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   154.83 μs | 370.04 μs | 20.283 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    67.42 μs |  83.69 μs |  4.587 μs |  0.44 |    0.05 |    3.2 KB |        0.30 |
| UpdateAsync        |    79.77 μs | 121.97 μs |  6.686 μs |  0.52 |    0.07 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,362.14 μs | 433.04 μs | 23.737 μs |  8.89 |    0.97 | 328.38 KB |       31.20 |
