```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  4.729 ns |  0.7141 ns | 0.0391 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 26.539 ns | 17.0136 ns | 0.9326 ns |  5.61 |    0.18 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 20.796 ns |  2.6453 ns | 0.1450 ns |  4.40 |    0.04 | 0.0091 |     152 B |        6.33 |
