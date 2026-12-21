```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,905.5 μs | 18,236.98 μs | 999.63 μs |  1.00 |    0.00 |      - |      - |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   897.4 μs |     25.64 μs |   1.41 μs |  0.63 |    0.39 | 6.8359 | 0.9766 | 125.56 KB |        7.15 |
