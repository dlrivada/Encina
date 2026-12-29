```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   202.43 μs | 119.76 μs |  6.564 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    58.83 μs |  70.66 μs |  3.873 μs |  0.29 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    79.86 μs |  26.24 μs |  1.438 μs |  0.39 |    0.01 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,274.40 μs | 396.84 μs | 21.752 μs |  6.30 |    0.20 | 326.75 KB |       31.28 |
