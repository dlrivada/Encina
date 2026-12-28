```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 178.52 μs |  20.52 μs |  1.125 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  75.56 μs |  16.55 μs |  0.907 μs |  0.42 |    0.00 |   3.18 KB |        0.30 |
| UpdateAsync        |  88.36 μs |  24.96 μs |  1.368 μs |  0.49 |    0.01 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 913.06 μs | 208.10 μs | 11.407 μs |  5.11 |    0.06 | 326.75 KB |       31.28 |
