```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   134.85 μs |  3.436 μs |  4.703 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    54.76 μs |  2.239 μs |  3.211 μs |  0.41 |    0.03 |    3.2 KB |        0.30 |
| UpdateAsync        |    72.65 μs |  3.492 μs |  4.896 μs |  0.54 |    0.04 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,263.28 μs | 12.635 μs | 18.520 μs |  9.38 |    0.34 | 328.38 KB |       31.20 |
