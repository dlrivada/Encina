```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    66.17 μs | 319.86 μs | 17.53 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   694.86 μs | 985.25 μs | 54.00 μs | 10.95 |    2.33 |  142.13 KB |       51.25 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,722.63 μs | 619.53 μs | 33.96 μs | 74.43 |   15.02 | 1297.94 KB |      467.99 |
| MarkAsProcessedAsync                |   174.67 μs | 302.67 μs | 16.59 μs |  2.75 |    0.60 |   11.71 KB |        4.22 |
