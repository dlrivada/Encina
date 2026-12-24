```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,299.4 ns | 1,345.1 ns | 73.73 ns |  1.00 |    0.00 |    2 | 0.0629 | 0.0305 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               |   871.9 ns | 1,453.4 ns | 79.67 ns |  0.67 |    0.06 |    1 | 0.0343 | 0.0172 |     592 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    |   850.6 ns |   498.2 ns | 27.31 ns |  0.66 |    0.04 |    1 | 0.0343 | 0.0172 |     592 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; |   831.7 ns |   159.2 ns |  8.73 ns |  0.64 |    0.03 |    1 | 0.0343 | 0.0172 |     592 B |        0.56 |
