```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.08 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error       | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,179.3 μs | 7,805.92 μs | 427.87 μs | 942.9 μs |  1.00 |    0.00 |      - |   17.6 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   923.0 μs |    99.29 μs |   5.44 μs | 920.7 μs |  0.84 |    0.22 | 6.8359 | 125.58 KB |        7.14 |
