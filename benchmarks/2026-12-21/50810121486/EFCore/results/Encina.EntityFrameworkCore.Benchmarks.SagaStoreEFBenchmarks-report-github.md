```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           |   152.22 μs | 101.58 μs | 5.568 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    60.53 μs |  54.85 μs | 3.006 μs |  0.40 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    75.68 μs |  60.75 μs | 3.330 μs |  0.50 |    0.02 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,147.26 μs | 136.08 μs | 7.459 μs |  7.54 |    0.24 | 326.87 KB |       31.29 |
