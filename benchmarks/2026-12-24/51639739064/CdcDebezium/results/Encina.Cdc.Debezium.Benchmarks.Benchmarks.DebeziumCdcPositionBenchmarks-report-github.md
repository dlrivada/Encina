```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.797 ns |  3.583 ns | 0.1964 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 40.168 ns |  7.296 ns | 0.3999 ns |  5.91 |    0.15 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 35.764 ns | 19.015 ns | 1.0423 ns |  5.26 |    0.19 | 0.0018 |     152 B |        6.33 |
