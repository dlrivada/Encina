```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,821.8 ns | 60.40 ns | 90.40 ns |  1.00 |    0.00 |    3 | 0.0553 | 0.0267 |     976 B |        1.00 |
| &#39;Reject assessment&#39;  | 1,072.7 ns | 31.53 ns | 46.22 ns |  0.59 |    0.04 |    2 | 0.0210 | 0.0191 |     400 B |        0.41 |
| &#39;Request revision&#39;   | 1,079.4 ns | 34.27 ns | 51.29 ns |  0.59 |    0.04 |    2 | 0.0210 | 0.0191 |     400 B |        0.41 |
| &#39;Expire assessment&#39;  |   929.7 ns | 26.22 ns | 39.25 ns |  0.51 |    0.03 |    1 | 0.0210 | 0.0200 |     368 B |        0.38 |
