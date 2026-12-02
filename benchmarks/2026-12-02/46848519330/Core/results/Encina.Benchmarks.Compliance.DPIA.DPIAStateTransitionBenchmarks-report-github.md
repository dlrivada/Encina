```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,584.4 ns | 2,971.4 ns | 162.87 ns |  1.00 |    0.00 |    2 | 0.0553 | 0.0286 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  |   921.2 ns |   448.4 ns |  24.58 ns |  0.59 |    0.05 |    1 | 0.0219 | 0.0210 |     384 B |        0.41 |
| &#39;Request revision&#39;   |   883.0 ns |   539.4 ns |  29.56 ns |  0.56 |    0.05 |    1 | 0.0219 | 0.0210 |     384 B |        0.41 |
| &#39;Expire assessment&#39;  |   735.2 ns |   326.3 ns |  17.89 ns |  0.47 |    0.04 |    1 | 0.0210 | 0.0200 |     368 B |        0.39 |
