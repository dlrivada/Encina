```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error        | StdDev    | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|-------------:|----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,416.5 μs | 10,378.67 μs | 568.89 μs | 1,117.8 μs |  1.00 |    0.00 |      - |   17.7 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   791.2 μs |     60.64 μs |   3.32 μs |   792.2 μs |  0.61 |    0.17 | 3.9063 |  63.98 KB |        3.62 |
