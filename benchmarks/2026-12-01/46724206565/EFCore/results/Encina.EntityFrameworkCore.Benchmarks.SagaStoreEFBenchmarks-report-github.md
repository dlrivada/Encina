```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |  99.91 μs | 258.99 μs | 14.196 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  32.53 μs | 140.95 μs |  7.726 μs |  0.33 |    0.08 |    3.2 KB |        0.30 |
| UpdateAsync        |  44.99 μs | 206.25 μs | 11.305 μs |  0.46 |    0.11 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 639.16 μs | 255.34 μs | 13.996 μs |  6.48 |    0.82 | 328.38 KB |       31.20 |
