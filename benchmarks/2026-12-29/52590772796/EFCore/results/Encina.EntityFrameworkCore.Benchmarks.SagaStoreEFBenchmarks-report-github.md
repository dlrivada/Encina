```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   138.95 μs |  86.38 μs |  4.735 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    55.10 μs |  28.99 μs |  1.589 μs |  0.40 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    73.98 μs |  30.76 μs |  1.686 μs |  0.53 |    0.02 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,250.98 μs | 186.40 μs | 10.217 μs |  9.01 |    0.28 |  326.9 KB |       31.30 |
