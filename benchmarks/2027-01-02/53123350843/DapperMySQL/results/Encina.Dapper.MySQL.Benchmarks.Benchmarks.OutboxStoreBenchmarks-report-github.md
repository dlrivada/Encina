```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,313.0 μs | 9,286.60 μs | 509.03 μs |  1.00 |    0.00 |      - |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   452.2 μs |    22.39 μs |   1.23 μs |  0.39 |    0.16 | 2.9297 |   51.1 KB |        7.73 |
