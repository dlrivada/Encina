```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.590 ns |  0.1890 ns | 0.0104 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 37.163 ns | 17.9628 ns | 0.9846 ns |  5.64 |    0.13 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 30.239 ns |  2.3492 ns | 0.1288 ns |  4.59 |    0.02 | 0.0091 |     152 B |        6.33 |
