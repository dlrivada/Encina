```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.81GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  5.811 ns |  3.059 ns | 0.1677 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 29.701 ns | 26.256 ns | 1.4392 ns |  5.11 |    0.25 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 24.602 ns |  3.166 ns | 0.1735 ns |  4.24 |    0.11 | 0.0091 |     152 B |        6.33 |
