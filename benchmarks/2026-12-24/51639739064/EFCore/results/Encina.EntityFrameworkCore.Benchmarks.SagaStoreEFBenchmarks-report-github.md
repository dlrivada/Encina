```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 130.83 μs | 125.43 μs |  6.875 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  48.84 μs |  69.96 μs |  3.835 μs |  0.37 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |  61.34 μs |  95.94 μs |  5.259 μs |  0.47 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 913.56 μs | 324.52 μs | 17.788 μs |  7.00 |    0.33 | 326.75 KB |       31.28 |
