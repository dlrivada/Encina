```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    47.64 μs |   204.19 μs | 11.19 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   434.53 μs | 1,030.04 μs | 56.46 μs |  9.48 |    2.27 |  141.97 KB |       51.19 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,498.11 μs |   877.58 μs | 48.10 μs | 54.49 |   11.48 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   109.87 μs |   383.82 μs | 21.04 μs |  2.40 |    0.65 |   11.71 KB |        4.22 |
