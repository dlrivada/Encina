```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.81GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|---------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           |   146.30 μs | 97.08 μs | 5.321 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    55.64 μs | 24.94 μs | 1.367 μs |  0.38 |    0.01 |    3.2 KB |        0.30 |
| UpdateAsync        |    72.26 μs | 40.66 μs | 2.229 μs |  0.49 |    0.02 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,270.45 μs | 86.40 μs | 4.736 μs |  8.69 |    0.27 | 328.38 KB |       31.20 |
