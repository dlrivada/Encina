```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|-----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   204.67 μs | 202.575 μs | 11.104 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    77.27 μs |   9.159 μs |  0.502 μs |  0.38 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    98.41 μs |  67.053 μs |  3.675 μs |  0.48 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,160.51 μs | 207.559 μs | 11.377 μs |  5.68 |    0.27 | 327.05 KB |       31.31 |
