```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.82GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.120 ns |  4.311 ns | 0.2363 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 40.569 ns | 16.423 ns | 0.9002 ns |  5.70 |    0.19 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 39.260 ns | 21.359 ns | 1.1707 ns |  5.52 |    0.21 | 0.0018 |     152 B |        6.33 |
