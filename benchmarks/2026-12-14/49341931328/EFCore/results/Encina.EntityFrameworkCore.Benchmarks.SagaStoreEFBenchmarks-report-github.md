```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   202.44 μs | 260.72 μs | 14.291 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    84.34 μs |  91.53 μs |  5.017 μs |  0.42 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |    97.65 μs |  44.55 μs |  2.442 μs |  0.48 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,152.22 μs | 146.77 μs |  8.045 μs |  5.71 |    0.35 | 327.13 KB |       31.32 |
