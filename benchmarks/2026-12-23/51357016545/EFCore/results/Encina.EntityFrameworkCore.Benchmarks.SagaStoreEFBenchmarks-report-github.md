```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|------------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   215.62 μs |   988.89 μs | 54.204 μs |  1.00 |    0.00 |  10.56 KB |        1.00 |
| AddAsync           |    69.95 μs |   271.43 μs | 14.878 μs |  0.34 |    0.10 |   3.18 KB |        0.30 |
| UpdateAsync        |    68.82 μs |   119.97 μs |  6.576 μs |  0.33 |    0.08 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,060.92 μs | 1,347.06 μs | 73.837 μs |  5.13 |    1.16 | 326.75 KB |       30.93 |
