```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.605 μs | 0.0421 μs | 0.0618 μs |  1.00 |    0.00 |    2 | 0.0648 | 0.0324 |    1120 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.113 μs | 0.0319 μs | 0.0468 μs |  0.69 |    0.04 |    1 | 0.0362 | 0.0172 |     640 B |        0.57 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.202 μs | 0.0473 μs | 0.0693 μs |  0.75 |    0.05 |    1 | 0.0362 | 0.0172 |     640 B |        0.57 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.105 μs | 0.0446 μs | 0.0640 μs |  0.69 |    0.05 |    1 | 0.0362 | 0.0172 |     640 B |        0.57 |
