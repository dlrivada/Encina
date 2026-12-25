```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,735.4 ns | 28.25 ns | 41.41 ns |  1.00 |    0.00 |    3 | 0.0553 | 0.0267 |     976 B |        1.00 |
| &#39;Reject assessment&#39;  | 1,035.5 ns | 20.02 ns | 28.71 ns |  0.60 |    0.02 |    2 | 0.0210 | 0.0191 |     400 B |        0.41 |
| &#39;Request revision&#39;   | 1,047.6 ns | 36.25 ns | 54.25 ns |  0.60 |    0.03 |    2 | 0.0210 | 0.0191 |     400 B |        0.41 |
| &#39;Expire assessment&#39;  |   957.3 ns | 27.45 ns | 39.36 ns |  0.55 |    0.03 |    1 | 0.0210 | 0.0200 |     368 B |        0.38 |
